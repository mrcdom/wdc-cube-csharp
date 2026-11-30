using System.Buffers;
using System.Net.WebSockets;
using System.Text;

namespace Wdc.Cube.Remote.Blazor;

/// <summary>A <see cref="ClientWebSocket"/> on the subprotocol of the bridge (the browser's WebSocket, in WebAssembly).</summary>
internal sealed class WebSocketRemoteSocket : IRemoteSocket
{
    private readonly ClientWebSocket _socket = new();

    public WebSocketRemoteSocket() => _socket.Options.AddSubProtocol(RemoteProtocol.Subprotocol);

    public int? CloseStatus => (int?)_socket.CloseStatus;

    public Task Connect(Uri uri, CancellationToken cancellationToken) => _socket.ConnectAsync(uri, cancellationToken);

    public async Task Send(string text, CancellationToken cancellationToken) =>
        await _socket.SendAsync(Encoding.UTF8.GetBytes(text), WebSocketMessageType.Text, true, cancellationToken).ConfigureAwait(false);

    public async Task<string?> Receive(CancellationToken cancellationToken)
    {
        var buffer = new ArrayBufferWriter<byte>();
        while (true)
        {
            var result = await _socket.ReceiveAsync(buffer.GetMemory(8192), cancellationToken).ConfigureAwait(false);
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

    public async Task Close()
    {
        if (_socket.State == WebSocketState.Open)
        {
            await _socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, string.Empty, CancellationToken.None).ConfigureAwait(false);
        }
    }

    public void Dispose() => _socket.Dispose();
}
