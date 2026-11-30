using System.Buffers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace Wdc.Cube.Remote.Server;

/// <summary>
/// One client's session: its application, the views of the scopes the client draws, and the protocol. Everything here
/// runs on the session's own dispatcher, one message at a time; a slow session never holds up another.
/// </summary>
/// <remarks>
/// A message is read in order: the handshake (when it carries a <c>clientKey</c>), then the events, each with the form
/// of its view; then the answer goes out with the views that changed, the address when it changed, and the views
/// released. A request id already run (sent again after a reconnection) is answered, not run again. Changes made
/// outside a message (a load that finished) go out as soon as the application flushes them.
/// </remarks>
internal sealed class RemoteSession
{
    private readonly RemoteSessions _sessions;
    private readonly WireCatalog _wires;
    private readonly ILogger _logger;
    private readonly TimeProvider _time;
    private readonly TimeSpan _lifetime;
    private readonly SessionCipher _cipher;
    private readonly Dictionary<string, RemoteView> _views = new(StringComparer.Ordinal);
    private readonly Dictionary<Scope, RemoteView> _viewsByScope = new(ReferenceEqualityComparer.Instance);
    private readonly List<RemoteView> _dirty = [];
    private readonly List<string> _released = [];
    private RemoteApplication? _application;
    private BrowserPresenter? _browser;
    private RemoteView? _browserView;
    private int _nextInstance = 1;
    private long _lastRequestId = -1;
    private bool _greeted;
    private bool _sendPosted;
    private long _expiresAt;

    private RemoteSession(string id, RemoteSessions sessions, WireCatalog wires, ILogger logger, TimeProvider time, TimeSpan lifetime)
    {
        _sessions = sessions;
        _wires = wires;
        _logger = logger;
        _time = time;
        _lifetime = lifetime;
        Id = id;
        LogId = id.Length > 8 ? id[..8] : id; // the id opens the session: only its start goes to the log
        _cipher = new SessionCipher(id);
        History = new RemoteHistoryManager(sessions.Signer);
        Touch();
    }

    public string Id { get; }

    public string LogId { get; }

    public SerialDispatcher Dispatcher { get; } = new();

    public RemoteHistoryManager History { get; }

    /// <summary>The socket the session answers on now.</summary>
    public RemoteConnection? Connection { get; private set; }

    public bool IsReleased { get; private set; }

    private RemoteApplication Application => _application ?? throw new InvalidOperationException("The session has not started.");

    /// <summary>Makes the session's application and starts it at <paramref name="path"/>, when the host signed it.</summary>
    public static async Task<RemoteSession> Start(string id, string? path, RemoteSessions sessions,
        Func<RemoteSessionContext, RemoteApplication> factory, IServiceProvider services)
    {
        var session = new RemoteSession(id, sessions, sessions.Wires, sessions.Logger, sessions.Time, sessions.Options.SessionLifetime);
        try
        {
            await session.Dispatcher.InvokeAsync(async () =>
            {
                var context = new RemoteSessionContext(session.History, session.Dispatcher, services, session._time);
                var application = factory(context);
                session._application = application;
                if (session.History.Read(path) is { } address)
                {
                    session.History.Accept(address);
                }

                session._browser = new BrowserPresenter(application.Application, session, application.Content);
                session._browserView = session.ViewOf(session._browser.Scope);
                await application.Start();
            });
        }
        catch
        {
            await session.Dispatcher.InvokeAsync(session.Release);
            throw;
        }

        return session;
    }

    /// <summary>Gives the session its lifetime again, from now.</summary>
    public void Touch() => Interlocked.Exchange(ref _expiresAt, (_time.GetUtcNow() + _lifetime).UtcTicks);

    public bool IsExpired(DateTimeOffset now) => Interlocked.Read(ref _expiresAt) < now.UtcTicks;

    // :: Messages

    /// <summary>Reads a client message that came on <paramref name="connection"/>, and answers it.</summary>
    public async Task Receive(RemoteConnection connection, JsonElement request)
    {
        Touch();
        var requestId = request.TryGetProperty("requestId", out var id) && id.TryGetInt64(out var number) ? number : _lastRequestId;
        var ping = request.TryGetProperty("ping", out var p) && p.ValueKind == JsonValueKind.True;

        if (RemoteMessages.ClientKey(request) is { } clientKey)
        {
            Handshake(connection, request, requestId, clientKey, ping);
            return;
        }

        if (!connection.Handshaken)
        {
            connection.Send(RemoteMessages.Refusal(requestId));
            return;
        }

        var again = requestId <= _lastRequestId; // already run: sent again after a reconnection
        if (!again)
        {
            _lastRequestId = requestId;
            await RunEvents(request);
        }

        Application.Application.Updates.FlushNow();
        Answer(connection, requestId, ping, serverKey: null, greeting: false, always: again);
    }

    private void Handshake(RemoteConnection connection, JsonElement request, long requestId, string clientKey, bool ping)
    {
        if (!RemoteMessages.SpeaksOurVersion(request))
        {
            _logger.LogWarning("Session {Session}: a client of another protocol version.", LogId);
            connection.Handshaken = false;
            connection.Send(RemoteMessages.Refusal(requestId));
            return;
        }

        string? serverKey = null;
        try
        {
            serverKey = _cipher.Handshake(clientKey);
        }
        catch (Exception caught) when (caught is CryptographicException or FormatException)
        {
            _logger.LogWarning("Session {Session}: the client's key was refused ({Reason}).", LogId, caught.Message);
        }

        // A page that saw no answer yet numbers its requests from 0 again (a reload): they are new. A page that did
        // (a reconnection) sends again what it has not seen answered, and what already ran is answered, not run again.
        if (requestId < 0)
        {
            _lastRequestId = -1;
        }

        connection.Handshaken = true;
        Connection = connection;
        if (_greeted)
        {
            MarkAllDirty(); // a reconnection: what went out on the lost socket may not have arrived
        }

        _greeted = true;
        Application.Application.Updates.FlushNow();
        Answer(connection, requestId, ping, serverKey, greeting: true);
    }

    private async Task RunEvents(JsonElement request)
    {
        if (!request.TryGetProperty("event", out var events) || events.ValueKind != JsonValueKind.Array)
        {
            return;
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        var lost = false;
        foreach (var item in events.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String || item.GetString() is not { } name || !seen.Add(name))
            {
                continue; // the same event twice in a message runs once
            }

            var colon = name.LastIndexOf(':');
            if (colon < 0 || !int.TryParse(name.AsSpan(colon + 1), out var code))
            {
                continue;
            }

            var viewId = name[..colon];
            if (!_views.TryGetValue(viewId, out var view))
            {
                lost = true;
                continue;
            }

            try
            {
                await view.Scope.DispatchEvent(code, FormOf(request, viewId));
            }
            catch (Exception caught) when (caught is ArgumentException or FormatException or InvalidOperationException or CryptographicException)
            {
                Application.Application.Unexpected($"Could not run the event {code} of the view {view.Wire.Vid}.", caught);
                MarkDirty(view);
            }
        }

        if (lost)
        {
            MarkAllDirty(); // the client named a view it should no longer have: it gets them all again
        }
    }

    private FormData FormOf(JsonElement request, string viewId)
    {
        if (!request.TryGetProperty(viewId, out var form) || form.ValueKind != JsonValueKind.Object)
        {
            return new FormData(new Dictionary<string, string?>(), _cipher.Ready ? _cipher.Decipher : null);
        }

        var values = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var value in form.EnumerateObject())
        {
            values[value.Name] = value.Value.ValueKind switch
            {
                JsonValueKind.String => value.Value.GetString(),
                JsonValueKind.Number => value.Value.GetRawText(),
                JsonValueKind.True => "true",
                JsonValueKind.False => "false",
                _ => null,
            };
        }

        return new FormData(values, _cipher.Ready ? _cipher.Decipher : null);
    }

    // :: Answers

    // Nothing changed and nobody asked (a ping, a handshake, a request sent again): no answer.
    private void Answer(RemoteConnection connection, long requestId, bool ping, string? serverKey, bool greeting, bool always = false)
    {
        var address = greeting || History.AddressChanged ? History.SignedAddress : null;
        if (!ping && !greeting && !always && address is null && _dirty.Count == 0 && _released.Count == 0)
        {
            return;
        }

        var buffer = new ArrayBufferWriter<byte>();
        var written = new List<RemoteView>();
        using (var json = new Utf8JsonWriter(buffer))
        {
            json.WriteStartObject();
            json.WriteNumber("requestId", requestId);
            if (ping)
            {
                json.WriteBoolean("ping", true);
            }

            if (serverKey is not null)
            {
                json.WriteString("serverKey", serverKey);
            }

            if (greeting)
            {
                json.WriteNumber("protocol", RemoteProtocol.Version);
            }

            if (address is not null)
            {
                json.WriteString("uri", address);
            }

            WriteViews(json, written);
            if (_released.Count > 0)
            {
                json.WriteStartArray("releasedViews");
                foreach (var id in _released)
                {
                    json.WriteStringValue(id);
                }

                json.WriteEndArray();
                _released.Clear();
            }

            json.WriteEndObject();
        }

        History.Sent();
        connection.Send(Encoding.UTF8.GetString(buffer.WrittenSpan));
        foreach (var view in written)
        {
            view.Scope.MarkRendered();
        }
    }

    // The dirty views, and every view made while writing them: a parent and its new children go out together.
    private void WriteViews(Utf8JsonWriter json, List<RemoteView> written)
    {
        if (_dirty.Count == 0)
        {
            return;
        }

        var done = new HashSet<RemoteView>();
        json.WriteStartArray("scopes");
        while (_dirty.Count > 0)
        {
            var batch = _dirty.ToList();
            _dirty.Clear();
            foreach (var view in batch.Where(v => !v.Released && done.Add(v)))
            {
                view.Write(json);
                written.Add(view);
            }
        }

        json.WriteEndArray();
    }

    /// <summary>Sends what changed outside a message, if the client is there to get it.</summary>
    private void SendPending()
    {
        _sendPosted = false;
        if (!IsReleased && Connection is { Handshaken: true } connection)
        {
            Answer(connection, _lastRequestId, ping: false, serverKey: null, greeting: false);
        }
    }

    // :: Views

    /// <summary>The view of <paramref name="scope"/>, made (and to be sent) the first time a scope holding it is written.</summary>
    public RemoteView ViewOf(Scope scope)
    {
        if (_viewsByScope.TryGetValue(scope, out var view))
        {
            return view;
        }

        var wire = _wires.For(scope)
            ?? throw new InvalidOperationException($"{scope.GetType().Name} has no wire: describe it with the other scopes.");
        var id = scope is BrowserScope ? RemoteProtocol.BrowserViewId : $"{wire.Vid}:{_nextInstance++}";
        view = new RemoteView(this, scope, wire, id);
        _views[id] = view;
        _viewsByScope[scope] = view;
        MarkDirty(view);
        return view;
    }

    public void MarkDirty(RemoteView view)
    {
        if (view.Released || _dirty.Contains(view))
        {
            return;
        }

        _dirty.Add(view);
        if (!_sendPosted && Connection is not null)
        {
            _sendPosted = true;
            Dispatcher.Post(SendPending);
        }
    }

    public void MarkAllDirty()
    {
        foreach (var view in _views.Values)
        {
            MarkDirty(view);
        }
    }

    /// <summary>The view was released: the client drops it.</summary>
    public void Forget(RemoteView view)
    {
        _views.Remove(view.Id);
        _viewsByScope.Remove(view.Scope);
        _dirty.Remove(view);
        _released.Add(view.Id);
    }

    // :: The address

    /// <summary>Follows the address the client shows, when the host signed it; otherwise the client is corrected.</summary>
    public async Task GoTo(string path)
    {
        if (History.Read(path) is not { } address)
        {
            if (!string.IsNullOrEmpty(path.TrimStart('#', '/')))
            {
                History.Resend();
            }

            return;
        }

        if (!string.Equals(address, History.Location, StringComparison.Ordinal))
        {
            History.Accept(address);
            await Application.Application.FlipToIntentString(address);
        }
    }

    // :: Life

    /// <summary>The socket closed: a session that does not outlive it is released.</summary>
    public void Closed(RemoteConnection connection)
    {
        if (IsReleased || !ReferenceEquals(Connection, connection))
        {
            return; // another socket took over
        }

        Connection = null;
        if (!Application.KeepsSessionWithoutConnection())
        {
            Release();
        }
    }

    /// <summary>Past its life: released without a socket; with one, it lives on.</summary>
    public void Expire()
    {
        if (Connection is null)
        {
            Release();
        }
        else
        {
            Touch();
        }
    }

    /// <summary>Releases the views, the browser tab and the application; the dispatcher stops after what is queued.</summary>
    public void Release()
    {
        if (IsReleased)
        {
            return;
        }

        IsReleased = true;
        try
        {
            _browserView?.Release();
            _browser?.Release();
            _application?.Application.Release();
        }
        catch (Exception caught)
        {
            _logger.LogError(caught, "Session {Session}: releasing it failed.", LogId);
        }
        finally
        {
            _cipher.Dispose();
            _sessions.Forget(this);
            Dispatcher.Dispose();
            _logger.LogDebug("Session {Session} released.", LogId);
        }
    }
}
