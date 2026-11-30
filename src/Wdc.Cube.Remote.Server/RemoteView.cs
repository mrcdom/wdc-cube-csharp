using System.Text.Json;

namespace Wdc.Cube.Remote.Server;

/// <summary>
/// The client's view of one scope, known by its id (<c>&lt;vid&gt;:&lt;instance&gt;</c>). Writing the scope is
/// drawing it, and that is where a scope that left is noticed: each view keeps the views it referred to the last time
/// it was written and lets go of those it no longer refers to, with the views below them that nobody else refers to.
/// </summary>
internal sealed class RemoteView : IScopeView
{
    private readonly RemoteSession _session;
    private readonly IDisposable _binding;
    private readonly HashSet<RemoteView> _holders = [];
    private HashSet<RemoteView> _children = [];

    public RemoteView(RemoteSession session, Scope scope, IScopeWire wire, string id)
    {
        _session = session;
        Scope = scope;
        Wire = wire;
        Id = id;
        _binding = scope.Attach(this);
    }

    public string Id { get; }

    public Scope Scope { get; }

    public IScopeWire Wire { get; }

    public bool Released { get; private set; }

    public void Invalidate(Scope scope) => _session.MarkDirty(this);

    /// <summary>Writes the scope as the object of this view; the views it no longer refers to are released.</summary>
    public void Write(Utf8JsonWriter json)
    {
        var written = new HashSet<RemoteView>();
        json.WriteStartObject();
        json.WriteString("id", Id);
        Wire.Write(Scope, new ScopeWriter(json, child =>
        {
            var view = _session.ViewOf(child);
            view._holders.Add(this);
            written.Add(view);
            return view.Id;
        }));
        json.WriteEndObject();

        var before = _children;
        _children = written;
        foreach (var child in before.Where(c => !written.Contains(c)))
        {
            child.DropHolder(this);
        }
    }

    /// <summary>Lets go of this view: the scope no longer tells it of changes, and the client drops it.</summary>
    public void Release()
    {
        if (Released)
        {
            return;
        }

        Released = true;
        _binding.Dispose();
        _session.Forget(this);
        var gone = _children;
        _children = [];
        foreach (var child in gone)
        {
            child.DropHolder(this);
        }
    }

    private void DropHolder(RemoteView holder)
    {
        _holders.Remove(holder);
        if (_holders.Count == 0)
        {
            Release();
        }
    }
}
