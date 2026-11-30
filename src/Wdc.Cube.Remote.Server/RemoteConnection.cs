using System.Net.WebSockets;
using System.Text;
using System.Threading.Channels;

namespace Wdc.Cube.Remote.Server;

/// <summary>
/// A client's socket. Answers wait in a queue of their own and go out in order; a client that falls too far behind is
/// disconnected, and nothing else waits for it.
/// </summary>
internal sealed class RemoteConnection
{
    private readonly WebSocket _socket;
    private readonly Channel<string> _out;

    public RemoteConnection(WebSocket socket, int maxPending)
    {
        _socket = socket;
        _out = Channel.CreateBounded<string>(new BoundedChannelOptions(maxPending) { SingleReader = true, FullMode = BoundedChannelFullMode.Wait });
    }

    /// <summary>Whether this socket's handshake was accepted: before it, nothing the client sends is read.</summary>
    public bool Handshaken { get; set; }

    /// <summary>Queues <paramref name="text"/>; a full queue drops the client.</summary>
    public void Send(string text)
    {
        if (!_out.Writer.TryWrite(text))
        {
            _out.Writer.TryComplete();
            _socket.Abort();
        }
    }

    /// <summary>Sends what is queued, until <see cref="Complete"/>.</summary>
    public async Task Run(CancellationToken cancellationToken)
    {
        try
        {
            await foreach (var text in _out.Reader.ReadAllAsync(cancellationToken).ConfigureAwait(false))
            {
                await _socket.SendAsync(Encoding.UTF8.GetBytes(text), WebSocketMessageType.Text, true, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (Exception caught) when (caught is WebSocketException or IOException or OperationCanceledException or ObjectDisposedException)
        {
            // the socket went away: the receiving side ends the connection
        }
    }

    public void Complete() => _out.Writer.TryComplete();
}
