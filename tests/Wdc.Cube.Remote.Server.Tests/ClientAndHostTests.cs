using System.Buffers;
using System.Net.WebSockets;
using System.Text;
using Wdc.Cube.Remote.Blazor;
using Wdc.Cube.Remote.Conformance;
using Wdc.Cube.Remote.Conformance.Wire;
using LibraryClient = Wdc.Cube.Remote.Blazor.RemoteClient;

namespace Wdc.Cube.Remote.Server.Tests;

/// <summary>This library's client against this library's host: the same scopes on both sides, and actions as events.</summary>
public sealed class ClientAndHostTests
{
    [Fact]
    public async Task TheClientsScopes_FollowTheHostsPresenters()
    {
        await using var host = await RemoteTestHost.Start();
        var sessionId = host.NewSessionId();
        using var dispatcher = new SerialDispatcher();
        using var cipher = new DotNetClientCipher(sessionId);
        await using var client = new LibraryClient(new RemoteClientSettings(
            new Uri(host.Server.BaseAddress, "/dispatcher/" + sessionId), ConformanceWires.Catalog, dispatcher, cipher,
            new AddressBar(), () => new TestServerSocket(host), Reload: () => { }, InvalidSession: () => { }));

        await client.Start();
        var counter = await Eventually(dispatcher, () => client.Browser.Content as ConformanceScope);

        await dispatcher.InvokeAsync(() => counter.OnIncrement());
        await dispatcher.InvokeAsync(() => counter.OnAdd("first"));
        await Eventually(dispatcher, () => counter.Rows.Count == 1 ? counter : null);

        Assert.Equal(1, counter.Count);
        Assert.Equal(1, host.Apps[0].Scope.Count);
        Assert.Equal("first", counter.Rows[0].Label);

        await dispatcher.InvokeAsync(() => counter.Rows[0].OnRemove());
        await Eventually(dispatcher, () => counter.Rows.Count == 0 ? counter : null);
        Assert.Empty(host.Apps[0].Scope.Rows);
    }

    private static async Task<T> Eventually<T>(SerialDispatcher dispatcher, Func<T?> read)
        where T : class
    {
        for (var i = 0; i < 250; i++)
        {
            if (await dispatcher.InvokeAsync(read) is { } value)
            {
                return value;
            }

            await Task.Delay(20, TestContext.Current.CancellationToken);
        }

        throw new TimeoutException("The client did not get there.");
    }

    private sealed class AddressBar : IAddressBar
    {
        public string Current { get; private set; } = string.Empty;

        public event Action<string>? Moved
        {
            add { }
            remove { }
        }

        public void Show(string address) => Current = address;
    }

    // The test server's WebSocket, as the client's socket.
    private sealed class TestServerSocket(RemoteTestHost host) : IRemoteSocket
    {
        private WebSocket? _socket;

        public int? CloseStatus => (int?)_socket?.CloseStatus;

        public async Task Connect(Uri uri, CancellationToken cancellationToken)
        {
            var client = host.Server.CreateWebSocketClient();
            client.SubProtocols.Add(RemoteProtocol.Subprotocol);
            _socket = await client.ConnectAsync(uri, cancellationToken);
        }

        public Task Send(string text, CancellationToken cancellationToken) =>
            _socket!.SendAsync(Encoding.UTF8.GetBytes(text), WebSocketMessageType.Text, true, cancellationToken);

        public async Task<string?> Receive(CancellationToken cancellationToken)
        {
            var buffer = new ArrayBufferWriter<byte>();
            while (true)
            {
                var result = await _socket!.ReceiveAsync(buffer.GetMemory(8192), cancellationToken);
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    return null;
                }

                buffer.Advance(result.Count);
                if (result.EndOfMessage)
                {
                    return Encoding.UTF8.GetString(buffer.WrittenSpan);
                }
            }
        }

        public Task Close() => _socket?.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, string.Empty, CancellationToken.None) ?? Task.CompletedTask;

        public void Dispose() => _socket?.Dispose();
    }
}
