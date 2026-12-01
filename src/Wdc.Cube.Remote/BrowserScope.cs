namespace Wdc.Cube.Remote;

/// <summary>An alert of the browser tab: the client turns its id and arguments into a text (-1, an unexpected error).</summary>
public sealed record BrowserAlert(int Id, IReadOnlyList<string> Args);

/// <summary>
/// The browser tab of a remote client: the frame around the application's root scope, with the client's own events.
/// It belongs to the protocol, not to the application: its view is the client's top one
/// (<see cref="RemoteProtocol.BrowserViewId"/>).
/// </summary>
public sealed class BrowserScope : Scope
{
    /// <summary>The event that starts the client, with the page's address (<c>p.path</c>).</summary>
    public const int StartEvent = -1;

    /// <summary>The address changed in the browser (Back, Forward), with the new one (<c>p.path</c>).</summary>
    public const int HistoryEvent = -2;

    /// <summary>The user dismissed the alert.</summary>
    public const int AlertOkEvent = 1;

    /// <summary>The client is still there.</summary>
    public const int KeepAliveEvent = 2;

    /// <summary>The name of the address in the form of <see cref="StartEvent"/> and <see cref="HistoryEvent"/>.</summary>
    public const string PathParam = "p.path";

    /// <summary>The alert on screen, or none.</summary>
    public BrowserAlert? AlertMessage { get; set => Set(ref field, value); }

    /// <summary>The application's root scope.</summary>
    public Scope? Content { get; set => Set(ref field, value); }

    /// <summary>Runs when the user dismisses the alert (<see cref="AlertOkEvent"/>).</summary>
    public Func<Task> OnAlertOk { get; set; } = ScopeActions.Unbound();

    /// <summary>Runs when the client says it is still there (<see cref="KeepAliveEvent"/>).</summary>
    public Func<Task> OnKeepAlive { get; set; } = ScopeActions.Unbound();

    /// <summary>Runs when the client starts, with the page's address (<see cref="StartEvent"/>).</summary>
    public Func<string, Task> OnStart { get; set; } = ScopeActions.Unbound<string>();

    /// <summary>Runs when the address changes in the browser, with the new one (<see cref="HistoryEvent"/>).</summary>
    public Func<string, Task> OnHistoryChanged { get; set; } = ScopeActions.Unbound<string>();
}
