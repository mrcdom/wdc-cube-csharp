namespace Wdc.Cube.Remote.Blazor;

/// <summary>The client's side of the socket: whole text messages, in and out.</summary>
internal interface IRemoteSocket : IDisposable
{
    Task Connect(Uri uri, CancellationToken cancellationToken);

    Task Send(string text, CancellationToken cancellationToken);

    /// <summary>The next message, or <see langword="null"/> when the host closed the socket.</summary>
    Task<string?> Receive(CancellationToken cancellationToken);

    /// <summary>Why the host closed the socket, once it did.</summary>
    int? CloseStatus { get; }

    Task Close();
}
