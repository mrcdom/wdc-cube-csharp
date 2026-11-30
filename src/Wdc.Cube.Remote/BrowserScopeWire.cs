namespace Wdc.Cube.Remote;

/// <summary>How the browser tab travels: the same on every host and client of the protocol.</summary>
public sealed class BrowserScopeWire : ScopeWire<BrowserScope>
{
    public override string Vid => RemoteProtocol.BrowserVid;

    public override IReadOnlyList<WireEvent> Events { get; } =
    [
        new(BrowserScope.StartEvent, "OnStart", FormParam.Text(BrowserScope.PathParam)),
        new(BrowserScope.HistoryEvent, "OnHistoryChanged", FormParam.Text(BrowserScope.PathParam)),
        new(BrowserScope.AlertOkEvent, "OnAlertOk"),
        new(BrowserScope.KeepAliveEvent, "OnKeepAlive"),
    ];

    public override BrowserScope Create() => new();

    public override void Write(BrowserScope scope, ScopeWriter json)
    {
        json.Value("alertMessage", scope.AlertMessage, WriteAlert);
        json.View("content", scope.Content);
    }

    public override void Read(BrowserScope scope, ScopeReader json)
    {
        scope.AlertMessage = json.Value("alertMessage", ReadAlert);
        scope.Content = json.View<Scope>("content");
    }

    public override void Bind(BrowserScope scope, IRemoteView view)
    {
        scope.OnStart = path => view.Send(BrowserScope.StartEvent, form => form.Text(BrowserScope.PathParam, path));
        scope.OnHistoryChanged = path => view.Send(BrowserScope.HistoryEvent, form => form.Text(BrowserScope.PathParam, path));
        scope.OnAlertOk = () => view.Send(BrowserScope.AlertOkEvent);
        scope.OnKeepAlive = () => view.Send(BrowserScope.KeepAliveEvent);
    }

    private static void WriteAlert(ScopeWriter json, BrowserAlert alert)
    {
        json.Int32("id", alert.Id);
        json.Texts("args", alert.Args);
    }

    private static BrowserAlert ReadAlert(ScopeReader json) => new(json.Int32("id") ?? 0, json.Texts("args") ?? []);
}
