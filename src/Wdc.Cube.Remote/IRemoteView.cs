namespace Wdc.Cube.Remote;

/// <summary>The view of a scope on the client of a remote host: what its actions send.</summary>
public interface IRemoteView
{
    /// <summary>The id of the view (<c>&lt;vid&gt;:&lt;instance&gt;</c>).</summary>
    string Id { get; }

    /// <summary>Sends the event <paramref name="code"/> of this view, with the form <paramref name="form"/> writes.</summary>
    Task Send(int code, Action<FormWriter>? form = null);
}
