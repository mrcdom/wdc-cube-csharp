namespace Wdc.Cube.Remote.Blazor;

/// <summary>Where a remote client is with its host.</summary>
internal enum RemoteClientState
{
    Connecting,
    Connected,

    /// <summary>The socket was lost; the client tries again, waiting a little longer each time.</summary>
    Reconnecting,

    /// <summary>The host does not speak this page's version: it must be loaded again.</summary>
    Outdated,

    /// <summary>The page cannot cipher (no Web Crypto: an address that is not HTTPS or localhost).</summary>
    Insecure,
}
