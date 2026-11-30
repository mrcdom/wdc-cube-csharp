namespace Wdc.Cube.Remote;

/// <summary>
/// The bridge protocol, version 1: one WebSocket per page at <c>/dispatcher/&lt;session id&gt;</c>, with the
/// subprotocol <c>wdc</c>, one JSON object per message. The client opens every socket with a handshake (its ECDH key
/// and its version); the host answers it with its key and version, and then with the views that changed.
/// </summary>
public static class RemoteProtocol
{
    /// <summary>The version spoken here.</summary>
    public const int Version = 1;

    /// <summary>The subprotocol of the WebSocket.</summary>
    public const string Subprotocol = "wdc";

    /// <summary>The <c>error</c> of the answer to a client whose version the host does not speak.</summary>
    public const string Unsupported = "unsupported-protocol";

    /// <summary>
    /// The close status of a socket whose session id the host did not make: the page must start over, with a new id.
    /// </summary>
    public const int InvalidSessionClose = 4001;

    /// <summary>The cookie the page gets its session id in.</summary>
    public const string SessionCookie = "app_id";

    /// <summary>The vid of the browser tab (<see cref="BrowserScope"/>), whose view is always instance 0.</summary>
    public const string BrowserVid = "7b32e816a191";

    /// <summary>The id of the browser tab's view.</summary>
    public const string BrowserViewId = BrowserVid + ":0";

    /// <summary>The versions a host of this library accepts.</summary>
    public static IReadOnlyList<int> Versions { get; } = [Version];
}
