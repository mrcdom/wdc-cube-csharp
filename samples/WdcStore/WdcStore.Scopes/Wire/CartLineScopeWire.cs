// Generated from WdcStore.Generators/Metadata/scopes/CartLineScope.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Cube;
using Wdc.Cube.Remote;
using WdcStore.Scopes.Home.Cart;

namespace WdcStore.Scopes.Wire;

/// <summary>
/// How a CartLineScope travels to the client of a remote host, whose component 5d9e3c7a1f42 draws it.
/// </summary>
public sealed class CartLineScopeWire : ScopeWire<CartLineScope>
{
    public override string Vid => "5d9e3c7a1f42";

    public override IReadOnlyList<WireEvent> Events { get; } =
    [
        new(1, "OnRemove"),
        new(2, "OnChangeQuantity", FormParam.Int32("p.quantity")),
    ];

    public override CartLineScope Create() => new();

    public override void Write(CartLineScope scope, ScopeWriter json)
    {
        json.Int64("productId", scope.ProductId);
        json.Text("name", scope.Name);
        json.Text("priceLabel", scope.PriceLabel);
        json.Int32("quantity", scope.Quantity);
        json.Text("imageUrl", scope.ImageUrl);
    }

    public override void Read(CartLineScope scope, ScopeReader json)
    {
        scope.ProductId = json.Int64("productId") ?? 0;
        scope.Name = json.Text("name") ?? string.Empty;
        scope.PriceLabel = json.Text("priceLabel") ?? string.Empty;
        scope.Quantity = json.Int32("quantity") ?? 0;
        scope.ImageUrl = json.Text("imageUrl") ?? string.Empty;
    }

    public override void Bind(CartLineScope scope, IRemoteView view)
    {
        scope.OnRemove = () => view.Send(1);
        scope.OnChangeQuantity = quantity => view.Send(2, form => form.Int32("p.quantity", quantity));
    }

    // <custom-code>
    // </custom-code>
}
