// Generated from WdcStore.Generators/Metadata/scopes/AmendLineScope.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Cube;
using Wdc.Cube.Remote;
using WdcStore.Scopes.Home.Admin.Amend;

namespace WdcStore.Scopes.Wire;

/// <summary>
/// How a AmendLineScope travels to the client of a remote host, whose component 9a6e1c4b2d03 draws it.
/// </summary>
public sealed class AmendLineScopeWire : ScopeWire<AmendLineScope>
{
    public override string Vid => "9a6e1c4b2d03";

    public override IReadOnlyList<WireEvent> Events { get; } =
    [
        new(1, "OnChangeNewQuantity", FormParam.Int32("p.quantity")),
    ];

    public override AmendLineScope Create() => new();

    public override void Write(AmendLineScope scope, ScopeWriter json)
    {
        json.Int64("itemId", scope.ItemId);
        json.Text("name", scope.Name);
        json.Text("priceLabel", scope.PriceLabel);
        json.Int32("quantity", scope.Quantity);
        json.Int32("newQuantity", scope.NewQuantity);
    }

    public override void Read(AmendLineScope scope, ScopeReader json)
    {
        scope.ItemId = json.Int64("itemId") ?? 0;
        scope.Name = json.Text("name") ?? string.Empty;
        scope.PriceLabel = json.Text("priceLabel") ?? string.Empty;
        scope.Quantity = json.Int32("quantity") ?? 0;
        scope.NewQuantity = json.Int32("newQuantity") ?? 0;
    }

    public override void Bind(AmendLineScope scope, IRemoteView view)
    {
        scope.OnChangeNewQuantity = quantity => view.Send(1, form => form.Int32("p.quantity", quantity));
    }

    // <custom-code>
    // </custom-code>
}
