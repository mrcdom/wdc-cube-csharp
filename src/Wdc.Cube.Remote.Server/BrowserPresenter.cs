namespace Wdc.Cube.Remote.Server;

/// <summary>
/// Binds the browser tab's events (<see cref="BrowserScope"/>) around the application's root scope: start, the history,
/// the alert's OK, keep-alive. It belongs to the host; the application's presenters know nothing of it.
/// </summary>
internal sealed class BrowserPresenter : Presenter<CubeApplication, BrowserScope>
{
    private readonly RemoteSession _session;

    public BrowserPresenter(CubeApplication app, RemoteSession session, Scope content)
        : base(app, new BrowserScope())
    {
        _session = session;
        AutoUpdate = false; // a keep-alive changes nothing on screen
        Scope.Content = content;
        Scope.OnStart = Action(BrowserScope.StartEvent, FormParam.Text(BrowserScope.PathParam), OnStart);
        Scope.OnHistoryChanged = Action(BrowserScope.HistoryEvent, FormParam.Text(BrowserScope.PathParam), OnHistoryChanged);
        Scope.OnAlertOk = Action(BrowserScope.AlertOkEvent, () => Scope.AlertMessage = null);
        Scope.OnKeepAlive = Action(BrowserScope.KeepAliveEvent, _session.Touch);
    }

    // The client starts over (a reload with the same session): it gets every view again.
    private async Task OnStart(string path)
    {
        await _session.GoTo(path);
        _session.MarkAllDirty();
    }

    private Task OnHistoryChanged(string path) => _session.GoTo(path);
}
