using System.Text.Json.Nodes;
using Microsoft.Extensions.Time.Testing;
using Wdc.Cube.Remote.Conformance.Wire;

namespace Wdc.Cube.Remote.Blazor.Tests;

/// <summary>A client of the conformance application, its sockets, its clock, and the host's side of the cipher.</summary>
internal sealed class ClientHarness : IAsyncDisposable
{
    public const string SessionId = "test-session.signature";

    private readonly DotNetClientCipher _cipher = new(SessionId);

    public ClientHarness(string hash = "", IClientCipher? cipher = null)
    {
        Address = new TestAddressBar(hash);
        Client = new RemoteClient(new RemoteClientSettings(
            new Uri("ws://localhost/dispatcher/" + SessionId),
            ConformanceWires.Catalog,
            Dispatcher,
            cipher ?? _cipher,
            Address,
            NewSocket,
            Reload: () => Reloads++,
            InvalidSession: () => InvalidSessions++)
        {
            Time = Time,
        });
    }

    public SerialDispatcher Dispatcher { get; } = new();

    public FakeTimeProvider Time { get; } = new(DateTimeOffset.UtcNow);

    public TestAddressBar Address { get; }

    public RemoteClient Client { get; }

    public List<TestSocket> Sockets { get; } = [];

    public TestSocket Socket => Sockets[^1];

    /// <summary>The host's side of the session's cipher.</summary>
    public SessionCipher Host { get; } = new(SessionId);

    public int Reloads { get; private set; }

    public int InvalidSessions { get; private set; }

    /// <summary>The key of the last handshake the client sent.</summary>
    public string? ClientKey { get; private set; }

    public Task Start() => Client.Start();

    public Task On(Action action) => Dispatcher.InvokeAsync(action);

    public Task<T> On<T>(Func<T> func) => Dispatcher.InvokeAsync(func);

    /// <summary>The next message the client sends (keep-alives aside), or null when none comes in time.</summary>
    public async Task<JsonObject?> NextSent(TimeSpan? wait = null)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(wait ?? TimeSpan.FromSeconds(5));
        try
        {
            while (true)
            {
                while (Sockets.Count == 0)
                {
                    await Task.Delay(5, timeout.Token);
                }

                var text = await Socket.Sent.Reader.ReadAsync(timeout.Token);
                var message = JsonNode.Parse(text)!.AsObject();
                if (message["clientKey"] is { } key)
                {
                    ClientKey = (string?)key;
                }

                if (message["event"] is JsonArray events)
                {
                    foreach (var keepAlive in events.Where(e => (string?)e == RemoteProtocol.BrowserViewId + ":2").ToList())
                    {
                        events.Remove(keepAlive);
                    }

                    if (events.Count == 0 && message.Count <= 2)
                    {
                        continue; // nothing but a keep-alive
                    }
                }

                return message;
            }
        }
        catch (OperationCanceledException) when (!TestContext.Current.CancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    /// <summary>The host answers the handshake: its key, the version, and <paramref name="more"/>.</summary>
    public async Task<JsonObject> Greet(long requestId = -1, JsonObject? more = null)
    {
        var hello = await NextSent() ?? throw new InvalidOperationException("No handshake.");
        var answer = new JsonObject
        {
            ["requestId"] = requestId,
            ["ping"] = true,
            ["serverKey"] = Host.Handshake((string)hello["clientKey"]!),
            ["protocol"] = 1,
        };
        foreach (var (name, value) in more ?? [])
        {
            answer[name] = value?.DeepClone();
        }

        Socket.Deliver(answer.ToJsonString());
        return hello;
    }

    private TestSocket NewSocket()
    {
        var socket = new TestSocket();
        Sockets.Add(socket);
        return socket;
    }

    public async ValueTask DisposeAsync()
    {
        await Client.DisposeAsync();
        _cipher.Dispose();
        Host.Dispose();
        Dispatcher.Dispose();
    }
}
