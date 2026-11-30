namespace Wdc.Cube.Remote.Server;

/// <summary>The settings of the remote views host.</summary>
public sealed class RemoteOptions
{
    /// <summary>
    /// The key that signs the session ids and the addresses the clients get (HMAC-SHA256, 32 bytes or more). Several
    /// instances behind one address need the same key. Without one, Development uses a random key (sessions and
    /// addresses die with the process); any other environment refuses to start.
    /// </summary>
    public byte[]? Key { get; set; }

    /// <summary>How long a session lives without a message; a connected socket keeps extending it.</summary>
    public TimeSpan SessionLifetime { get; set; } = TimeSpan.FromMinutes(3);

    /// <summary>How often the sessions past their life are looked for.</summary>
    public TimeSpan CleanupInterval { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>The most sessions alive at once; a new one beyond it is refused, and its client tries again later.</summary>
    public int MaxSessions { get; set; } = 10_000;

    /// <summary>The largest message a client may send, in bytes; a larger one closes the socket.</summary>
    public int MaxMessageBytes { get; set; } = 64 * 1024;

    /// <summary>The most answers waiting to go out on a socket; a client that falls further behind is disconnected.</summary>
    public int MaxPendingAnswers { get; set; } = 256;

    /// <summary>How often the socket is pinged, so proxies keep it open.</summary>
    public TimeSpan KeepAliveInterval { get; set; } = TimeSpan.FromSeconds(15);

    /// <summary>The paths of the client's page, which get a new session id in a cookie (<c>UseCubeRemoteSession</c>).</summary>
    public IList<string> PagePaths { get; } = ["/", "/index.html"];
}
