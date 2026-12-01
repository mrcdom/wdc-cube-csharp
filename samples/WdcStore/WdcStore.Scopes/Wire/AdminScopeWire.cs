// Generated from WdcStore.Generators/Metadata/scopes/AdminScope.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Cube;
using Wdc.Cube.Remote;
using WdcStore.Scopes.Home.Admin;

namespace WdcStore.Scopes.Wire;

/// <summary>How a AdminScope travels to the client of a remote host, whose component 9a6e1c4b2d01 draws it.</summary>
public sealed class AdminScopeWire : ScopeWire<AdminScope>
{
    public override string Vid => "9a6e1c4b2d01";

    public override IReadOnlyList<WireEvent> Events { get; } =
    [
        new(1, "OnFilter", FormParam.Text("p.filter")),
        new(2, "OnPrevious"),
        new(3, "OnNext"),
        new(4, "OnOpenPurchase", FormParam.Int64("p.purchaseId")),
        new(5, "OnBack"),
    ];

    public override AdminScope Create() => new();

    public override void Write(AdminScope scope, ScopeWriter json)
    {
        json.View("content", scope.Content);
        json.Text("customerFilter", scope.CustomerFilter);
        json.Values("purchases", scope.Purchases, AdminPurchaseRowWire.Write);
        json.Boolean("loading", scope.Loading);
        json.Message("countLabel", scope.CountLabel);
        json.Message("pageLabel", scope.PageLabel);
        json.Boolean("hasPrevious", scope.HasPrevious);
        json.Boolean("hasNext", scope.HasNext);
    }

    public override void Read(AdminScope scope, ScopeReader json)
    {
        scope.Content = json.View<Scope>("content");
        scope.CustomerFilter = json.Text("customerFilter") ?? string.Empty;
        scope.Purchases = json.Values("purchases", AdminPurchaseRowWire.Read) ?? [];
        scope.Loading = json.Boolean("loading") ?? false;
        scope.CountLabel = json.Message("countLabel");
        scope.PageLabel = json.Message("pageLabel");
        scope.HasPrevious = json.Boolean("hasPrevious") ?? false;
        scope.HasNext = json.Boolean("hasNext") ?? false;
    }

    public override void Bind(AdminScope scope, IRemoteView view)
    {
        scope.OnFilter = filter => view.Send(1, form => form.Text("p.filter", filter));
        scope.OnPrevious = () => view.Send(2);
        scope.OnNext = () => view.Send(3);
        scope.OnOpenPurchase = purchaseId => view.Send(4, form => form.Int64("p.purchaseId", purchaseId));
        scope.OnBack = () => view.Send(5);
    }

    // <custom-code>
    // </custom-code>
}
