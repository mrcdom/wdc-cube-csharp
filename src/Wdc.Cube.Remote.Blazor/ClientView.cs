namespace Wdc.Cube.Remote.Blazor;

/// <summary>A view of the host on this client: its scope, rebuilt from the host's JSON, whose actions send events.</summary>
internal sealed class ClientView(RemoteClient client, string id, Scope scope, IScopeWire wire, ScopeUpdateManager manager) : IRemoteView
{
    public string Id => id;

    public Scope Scope => scope;

    public IScopeWire Wire => wire;

    public ScopeUpdateManager Manager => manager;

    public Task Send(int code, Action<FormWriter>? form = null) => client.Submit(id, code, form);
}
