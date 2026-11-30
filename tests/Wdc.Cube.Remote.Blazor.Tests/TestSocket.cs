using System.Threading.Channels;

namespace Wdc.Cube.Remote.Blazor.Tests;

/// <summary>A socket of the test: what the client sends is kept, what the host says is handed to it.</summary>
internal sealed class TestSocket : IRemoteSocket
{
    private readonly Channel<string?> _incoming = Channel.CreateUnbounded<string?>();

    public Channel<string> Sent { get; } = Channel.CreateUnbounded<string>();

    public int? CloseStatus { get; private set; }

    public bool Connected { get; private set; }

    public Task Connect(Uri uri, CancellationToken cancellationToken)
    {
        Connected = true;
        return Task.CompletedTask;
    }

    public Task Send(string text, CancellationToken cancellationToken)
    {
        Sent.Writer.TryWrite(text);
        return Task.CompletedTask;
    }

    public async Task<string?> Receive(CancellationToken cancellationToken) => await _incoming.Reader.ReadAsync(cancellationToken);

    /// <summary>The host says <paramref name="text"/>.</summary>
    public void Deliver(string text) => _incoming.Writer.TryWrite(text);

    /// <summary>The host closes the socket.</summary>
    public void CloseFromHost(int? status = null)
    {
        CloseStatus = status;
        _incoming.Writer.TryWrite(null);
    }

    public Task Close()
    {
        _incoming.Writer.TryWrite(null);
        return Task.CompletedTask;
    }

    public void Dispose()
    {
    }
}
