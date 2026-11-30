using System.Buffers;
using System.Globalization;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace Wdc.Cube.Remote.Blazor;

/// <summary>
/// The client of one remote session: the views of the scopes the host sends, rebuilt in the same scope classes, and
/// the channel their actions go through. Everything but the socket's own loop runs on the client's dispatcher.
/// </summary>
/// <remarks>
/// <para>
/// Every socket opens with a handshake (a new key, the version, the page's address), and nothing else goes on it until
/// the host answers: the answer says up to which request the host already has, and the rest go from there. Requests
/// made meanwhile wait in order and go out together, in one message.
/// </para>
/// <para>
/// A lost socket is opened again, waiting a little longer each time (2 s more per attempt, up to two minutes). A host
/// that does not speak this version, or a page that cannot cipher, stops the client; the browser's alert says why.
/// </para>
/// </remarks>
internal sealed class RemoteClient : IAsyncDisposable
{
    private readonly RemoteClientSettings _settings;
    private readonly PresentationDispatcher _dispatcher;
    private readonly UpdateScheduler _updates;
    private readonly WireCatalog _wires;
    private readonly Dictionary<string, ClientView> _views = new(StringComparer.Ordinal);
    private readonly Dictionary<Scope, ClientView> _byScope = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<string, Dictionary<string, object>> _typed = new(StringComparer.Ordinal);
    private readonly SortedDictionary<long, Request> _requests = [];
    private readonly CancellationTokenSource _stop = new();
    private long _nextRequestId;
    private long _lastSent = -1;
    private long _lastProcessed = -1;
    private IRemoteSocket? _socket;
    private bool _helloSent;
    private bool _helloAnswered;
    private bool _flushing;
    private string _path = "/";
    private ITimer? _keepAlive;
    private Task _running = Task.CompletedTask;
    private BrowserScope? _browser;

    public RemoteClient(RemoteClientSettings settings)
    {
        _settings = settings;
        _dispatcher = settings.Dispatcher;
        _updates = new UpdateScheduler(_dispatcher, settings.Time);
        _wires = new WireCatalog([new BrowserScopeWire(), .. settings.Wires.All]);
    }

    /// <summary>The browser tab: its content is the application's root scope.</summary>
    public BrowserScope Browser => _browser ?? throw new InvalidOperationException("The client has not started.");

    public RemoteClientState State { get; private set; } = RemoteClientState.Connecting;

    /// <summary>How many times in a row the socket was lost.</summary>
    public int Attempt { get; private set; }

    /// <summary>Raised on the dispatcher when <see cref="State"/> or <see cref="Attempt"/> changes.</summary>
    public event Action? StateChanged;

    /// <summary>Starts at the page's address, and connects.</summary>
    public Task Start() => _dispatcher.InvokeAsync(() =>
    {
        _browser = (BrowserScope)ViewOf(RemoteProtocol.BrowserViewId)!.Scope;
        var current = _settings.Address.Current;
        _path = string.IsNullOrEmpty(current) ? "/" : current;
        _settings.Address.Moved += OnMoved;
        _ = Browser.OnStart(_path); // waits for the handshake's answer
        _keepAlive = _settings.Time.CreateTimer(_ => _dispatcher.Post(KeepAlive), null, _settings.KeepAliveInterval, _settings.KeepAliveInterval);
        _running = Task.Run(Run);
    });

    // :: Views

    /// <summary>The view <paramref name="id"/>, made when it is new; <see langword="null"/> for a vid this client does not know.</summary>
    public ClientView? ViewOf(string id)
    {
        if (_views.TryGetValue(id, out var view))
        {
            return view;
        }

        var colon = id.LastIndexOf(':');
        if (colon < 0 || _wires.ForVid(id[..colon]) is not { } wire)
        {
            return null;
        }

        var scope = wire.Create();
        view = new ClientView(this, id, scope, wire, new ScopeUpdateManager(_updates, scope));
        wire.Bind(scope, view);
        _views[id] = view;
        _byScope[scope] = view;
        return view;
    }

    public ClientView? Find(string id) => _views.GetValueOrDefault(id);

    public string? IdOf(Scope scope) => _byScope.TryGetValue(scope, out var view) ? view.Id : null;

    // The scopes of an answer: every view first, then each one read (a scope may hold a view that comes after it).
    private void Apply(JsonElement scopes)
    {
        var read = new List<(ClientView View, JsonElement Json)>();
        foreach (var json in scopes.EnumerateArray())
        {
            if (json.ValueKind == JsonValueKind.Object && json.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.String
                && ViewOf(id.GetString()!) is { } view)
            {
                read.Add((view, json));
            }
        }

        foreach (var (view, json) in read)
        {
            view.Wire.Read(view.Scope, new ScopeReader(json, id => ViewOf(id)?.Scope));
        }
    }

    private void Drop(string id)
    {
        if (id != RemoteProtocol.BrowserViewId && _views.Remove(id, out var view))
        {
            _byScope.Remove(view.Scope);
            view.Manager.Release();
        }
    }

    // :: Requests

    /// <summary>What the user typed in a view, sent with the next event.</summary>
    public void SetField(string viewId, string name, object value) => FormOf(_typed, viewId)[name] = value;

    /// <summary>Sends the event <paramref name="code"/> of the view <paramref name="viewId"/>.</summary>
    public Task Submit(string viewId, int code, Action<FormWriter>? form = null)
    {
        if (State is RemoteClientState.Outdated or RemoteClientState.Insecure)
        {
            if (viewId == RemoteProtocol.BrowserViewId && code == BrowserScope.AlertOkEvent)
            {
                _settings.Reload(); // a new page brings what this one lacks
            }

            return Task.CompletedTask;
        }

        var request = new Request();
        foreach (var (id, fields) in _typed)
        {
            request.Forms[id] = fields;
        }

        _typed.Clear();
        if (form is not null)
        {
            var writer = new FormWriter();
            form(writer);
            foreach (var (name, value) in writer.Values)
            {
                FormOf(request.Forms, viewId)[name] = value;
            }
        }

        request.Events.Add($"{viewId}:{code.ToString(CultureInfo.InvariantCulture)}");
        _requests[_nextRequestId++] = request;
        return Flush();
    }

    private void KeepAlive()
    {
        if (_helloAnswered && _requests.Count == 0)
        {
            _ = Browser.OnKeepAlive();
        }
    }

    private void OnMoved(string address)
    {
        if (!string.Equals(address, _path, StringComparison.Ordinal))
        {
            _path = address;
            _ = Browser.OnHistoryChanged(address);
        }
    }

    // The requests not sent yet, in one message, once the handshake was answered.
    private async Task Flush()
    {
        if (_flushing)
        {
            return;
        }

        _flushing = true;
        try
        {
            while (_socket is { } socket && _helloAnswered && _requests.Keys.LastOrDefault(-1) > _lastSent)
            {
                var pending = _requests.Where(r => r.Key > _lastSent).ToList();
                if (await Compose(pending) is not { } message)
                {
                    return;
                }

                _lastSent = pending[^1].Key;
                await socket.Send(message, _stop.Token);
            }
        }
        catch (Exception caught) when (caught is WebSocketException or OperationCanceledException or ObjectDisposedException or IOException)
        {
            // the socket went away: what was not answered goes again on the next one
        }
        finally
        {
            _flushing = false;
        }
    }

    private async Task<string?> Compose(List<KeyValuePair<long, Request>> pending)
    {
        var forms = new Dictionary<string, Dictionary<string, object>>(StringComparer.Ordinal);
        foreach (var (_, request) in pending)
        {
            foreach (var (id, fields) in request.Forms)
            {
                foreach (var (name, value) in fields)
                {
                    FormOf(forms, id)[name] = value;
                }
            }
        }

        var buffer = new ArrayBufferWriter<byte>();
        using (var json = new Utf8JsonWriter(buffer))
        {
            json.WriteStartObject();
            json.WriteNumber("requestId", pending[^1].Key);
            json.WriteStartArray("event");
            foreach (var name in pending.SelectMany(r => r.Value.Events))
            {
                json.WriteStringValue(name);
            }

            json.WriteEndArray();
            foreach (var (id, fields) in forms)
            {
                json.WriteStartObject(id);
                foreach (var (name, value) in fields)
                {
                    if (value is FormSecret secret)
                    {
                        if (!_settings.Cipher.Ready)
                        {
                            Stop(RemoteClientState.Insecure, _settings.InsecureMessage);
                            return null;
                        }

                        json.WriteString(name, await _settings.Cipher.Cipher(secret.Text));
                        continue;
                    }

                    WriteValue(json, name, value);
                }

                json.WriteEndObject();
            }

            json.WriteEndObject();
        }

        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    private static void WriteValue(Utf8JsonWriter json, string name, object value)
    {
        switch (value)
        {
            case int number:
                json.WriteNumber(name, number);
                break;
            case long number:
                json.WriteNumber(name, number);
                break;
            case double number:
                json.WriteNumber(name, number);
                break;
            case decimal number:
                json.WriteNumber(name, number);
                break;
            case bool flag:
                json.WriteBoolean(name, flag);
                break;
            default:
                json.WriteString(name, Convert.ToString(value, CultureInfo.InvariantCulture));
                break;
        }
    }

    private static Dictionary<string, object> FormOf(Dictionary<string, Dictionary<string, object>> forms, string id)
    {
        if (!forms.TryGetValue(id, out var fields))
        {
            fields = new Dictionary<string, object>(StringComparer.Ordinal);
            forms[id] = fields;
        }

        return fields;
    }

    // :: The socket

    private async Task Run()
    {
        while (!_stop.IsCancellationRequested)
        {
            using var socket = _settings.NewSocket();
            try
            {
                await socket.Connect(_settings.Endpoint, _stop.Token).ConfigureAwait(false);
                if (!await _dispatcher.InvokeAsync(() => Opened(socket)).ConfigureAwait(false))
                {
                    return;
                }

                while (await socket.Receive(_stop.Token).ConfigureAwait(false) is { } text)
                {
                    await _dispatcher.InvokeAsync(() => Answer(text)).ConfigureAwait(false);
                }
            }
            catch (Exception caught) when (caught is WebSocketException or IOException or OperationCanceledException or ObjectDisposedException)
            {
                // lost: tried again below
            }

            if (_stop.IsCancellationRequested)
            {
                return;
            }

            var wait = await _dispatcher.InvokeAsync(() => Closed(socket)).ConfigureAwait(false);
            if (wait is not { } delay)
            {
                return;
            }

            try
            {
                await Task.Delay(delay, _settings.Time, _stop.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    // The handshake: a new key for this socket, the version, and where the page is.
    private async Task<bool> Opened(IRemoteSocket socket)
    {
        _socket = socket;
        _helloSent = false;
        _helloAnswered = false;
        if (await _settings.Cipher.Offer() is not { } clientKey)
        {
            Stop(RemoteClientState.Insecure, _settings.InsecureMessage);
            return false;
        }

        var buffer = new ArrayBufferWriter<byte>();
        using (var json = new Utf8JsonWriter(buffer))
        {
            json.WriteStartObject();
            json.WriteBoolean("ping", true);
            json.WriteNumber("requestId", _lastProcessed);
            json.WriteString("path", _path);
            json.WriteString("clientKey", clientKey);
            json.WriteNumber("protocol", RemoteProtocol.Version);
            json.WriteEndObject();
        }

        await socket.Send(Encoding.UTF8.GetString(buffer.WrittenSpan), _stop.Token);
        _helloSent = true;
        return true;
    }

    private async Task Answer(string text)
    {
        using var document = JsonDocument.Parse(text);
        var answer = document.RootElement;
        if (answer.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.String
            && error.GetString() == RemoteProtocol.Unsupported)
        {
            Stop(RemoteClientState.Outdated, _settings.OutdatedMessage);
            return;
        }

        if (_helloSent)
        {
            _helloAnswered = true; // the first answer on this socket answers its handshake
        }

        if (State != RemoteClientState.Connected || Attempt > 0)
        {
            State = RemoteClientState.Connected;
            Attempt = 0;
            StateChanged?.Invoke();
        }

        var requestId = answer.TryGetProperty("requestId", out var id) && id.TryGetInt64(out var number) ? number : _lastProcessed;
        if (answer.TryGetProperty("ping", out var ping) && ping.ValueKind == JsonValueKind.True)
        {
            _lastSent = requestId; // what the host does not have yet goes again
            _lastProcessed = requestId;
        }

        foreach (var done in _requests.Keys.Where(k => k <= requestId).ToList())
        {
            _requests.Remove(done);
        }

        _lastProcessed = Math.Max(_lastProcessed, requestId);

        if (answer.TryGetProperty("serverKey", out var serverKey) && serverKey.ValueKind == JsonValueKind.String)
        {
            await _settings.Cipher.Accept(serverKey.GetString()!);
        }

        if (answer.TryGetProperty("uri", out var uri) && uri.ValueKind == JsonValueKind.String)
        {
            _path = uri.GetString()!;
            _settings.Address.Show(_path);
        }

        if (answer.TryGetProperty("scopes", out var scopes) && scopes.ValueKind == JsonValueKind.Array)
        {
            Apply(scopes);
        }

        if (answer.TryGetProperty("releasedViews", out var released) && released.ValueKind == JsonValueKind.Array)
        {
            foreach (var view in released.EnumerateArray().Where(v => v.ValueKind == JsonValueKind.String))
            {
                Drop(view.GetString()!);
            }
        }

        await Flush();
    }

    // Lost: how long to wait before the next attempt, or null to stop.
    private TimeSpan? Closed(IRemoteSocket socket)
    {
        if (ReferenceEquals(_socket, socket))
        {
            _socket = null;
        }

        _helloSent = false;
        _helloAnswered = false;
        if (socket.CloseStatus == RemoteProtocol.InvalidSessionClose)
        {
            _settings.InvalidSession(); // the page starts over with a session id of the host
            return null;
        }

        if (State is RemoteClientState.Outdated or RemoteClientState.Insecure)
        {
            return null;
        }

        Attempt++;
        State = RemoteClientState.Reconnecting;
        StateChanged?.Invoke();
        return TimeSpan.FromSeconds(Math.Min(2 * Attempt, 120));
    }

    private void Stop(RemoteClientState state, string message)
    {
        State = state;
        Browser.AlertMessage = new BrowserAlert(-1, [message]);
        _requests.Clear();
        _stop.Cancel();
        _ = _socket?.Close();
        StateChanged?.Invoke();
    }

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        _keepAlive?.Dispose();
        _settings.Address.Moved -= OnMoved;
        try
        {
            await _running;
        }
        catch (OperationCanceledException)
        {
        }

        await _dispatcher.InvokeAsync(() =>
        {
            foreach (var view in _views.Values)
            {
                view.Manager.Release();
            }

            _views.Clear();
            _updates.Dispose();
        });
        _stop.Dispose();
    }

    private sealed class Request
    {
        public List<string> Events { get; } = [];

        public Dictionary<string, Dictionary<string, object>> Forms { get; } = new(StringComparer.Ordinal);
    }
}
