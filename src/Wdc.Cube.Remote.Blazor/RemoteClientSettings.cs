namespace Wdc.Cube.Remote.Blazor;

/// <summary>What a client needs from where it runs.</summary>
internal sealed record RemoteClientSettings(
    Uri Endpoint,
    WireCatalog Wires,
    PresentationDispatcher Dispatcher,
    IClientCipher Cipher,
    IAddressBar Address,
    Func<IRemoteSocket> NewSocket,
    Action Reload,
    Action InvalidSession)
{
    public TimeProvider Time { get; init; } = TimeProvider.System;

    public TimeSpan KeepAliveInterval { get; init; } = TimeSpan.FromSeconds(15);

    public string OutdatedMessage { get; init; } = "This page is out of date. Reload it to continue.";

    public string InsecureMessage { get; init; } = "This page needs a secure connection (HTTPS) to work.";
}
