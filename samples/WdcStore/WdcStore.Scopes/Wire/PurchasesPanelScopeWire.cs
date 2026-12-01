// Generated from WdcStore.Generators/Metadata/scopes/PurchasesPanelScope.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Cube;
using Wdc.Cube.Remote;
using WdcStore.Scopes.Home.Purchases;

namespace WdcStore.Scopes.Wire;

/// <summary>
/// How a PurchasesPanelScope travels to the client of a remote host, whose component b3c4d5e6f7a8 draws it.
/// </summary>
public sealed class PurchasesPanelScopeWire : ScopeWire<PurchasesPanelScope>
{
    public override string Vid => "b3c4d5e6f7a8";

    public override IReadOnlyList<WireEvent> Events { get; } =
    [
        new(1, "OnOpenReceipt", FormParam.Int64("p.purchaseId")),
        new(2, "OnPrevious"),
        new(3, "OnNext"),
    ];

    public override PurchasesPanelScope Create() => new();

    public override void Write(PurchasesPanelScope scope, ScopeWriter json)
    {
        json.Values("purchases", scope.Purchases, PurchaseCardWire.Write);
        json.Boolean("loading", scope.Loading);
        json.Message("countLabel", scope.CountLabel);
        json.Message("pageLabel", scope.PageLabel);
        json.Boolean("hasPrevious", scope.HasPrevious);
        json.Boolean("hasNext", scope.HasNext);
    }

    public override void Read(PurchasesPanelScope scope, ScopeReader json)
    {
        scope.Purchases = json.Values("purchases", PurchaseCardWire.Read) ?? [];
        scope.Loading = json.Boolean("loading") ?? false;
        scope.CountLabel = json.Message("countLabel");
        scope.PageLabel = json.Message("pageLabel");
        scope.HasPrevious = json.Boolean("hasPrevious") ?? false;
        scope.HasNext = json.Boolean("hasNext") ?? false;
    }

    public override void Bind(PurchasesPanelScope scope, IRemoteView view)
    {
        scope.OnOpenReceipt = purchaseId => view.Send(1, form => form.Int64("p.purchaseId", purchaseId));
        scope.OnPrevious = () => view.Send(2);
        scope.OnNext = () => view.Send(3);
    }

    // <custom-code>
    // </custom-code>
}
