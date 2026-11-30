namespace Wdc.Cube.Remote.Blazor;

/// <summary>The settings of the remote views client, and its texts (in English unless the application gives its own).</summary>
public sealed class RemoteClientOptions
{
    /// <summary>The path of the host's socket, before the session id.</summary>
    public string Endpoint { get; set; } = "/dispatcher/";

    /// <summary>How often the client tells the host it is still there.</summary>
    public TimeSpan KeepAliveInterval { get; set; } = TimeSpan.FromSeconds(15);

    /// <summary>The host does not speak this page's version.</summary>
    public string OutdatedMessage { get; set; } = "This page is out of date. Reload it to continue.";

    /// <summary>The page cannot cipher: it was not opened over HTTPS (or on localhost).</summary>
    public string InsecureMessage { get; set; } = "This page needs a secure connection (HTTPS) to work.";

    /// <summary>The page has no session id: it was not opened from its host.</summary>
    public string NoSessionMessage { get; set; } = "This page must be opened from its server.";

    /// <summary>Shown while the socket is being opened again.</summary>
    public string ReconnectingText { get; set; } = "Reconnecting…";

    /// <summary>The button that dismisses the alert.</summary>
    public string AlertOkText { get; set; } = "OK";
}
