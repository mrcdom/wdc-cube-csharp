// Generated from WdcStore.Generators/Metadata/scopes/ProductsPanelScope.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Cube;
using Wdc.Cube.Remote;
using WdcStore.Scopes.Home.Products;

namespace WdcStore.Scopes.Wire;

/// <summary>
/// How a ProductsPanelScope travels to the client of a remote host, whose component a1b2c3d4e5f6 draws it.
/// </summary>
public sealed class ProductsPanelScopeWire : ScopeWire<ProductsPanelScope>
{
    public override string Vid => "a1b2c3d4e5f6";

    public override IReadOnlyList<WireEvent> Events { get; } =
    [
        new(1, "OnOpenProduct", FormParam.Int64("p.productId")),
    ];

    public override ProductsPanelScope Create() => new();

    public override void Write(ProductsPanelScope scope, ScopeWriter json)
    {
        json.Values("products", scope.Products, ProductCardWire.Write);
        json.Boolean("loading", scope.Loading);
        json.Message("countLabel", scope.CountLabel);
    }

    public override void Read(ProductsPanelScope scope, ScopeReader json)
    {
        scope.Products = json.Values("products", ProductCardWire.Read) ?? [];
        scope.Loading = json.Boolean("loading") ?? false;
        scope.CountLabel = json.Message("countLabel");
    }

    public override void Bind(ProductsPanelScope scope, IRemoteView view)
    {
        scope.OnOpenProduct = productId => view.Send(1, form => form.Int64("p.productId", productId));
    }

    // <custom-code>
    // </custom-code>
}
