// Generated from WdcStore.Generators/Metadata/scopes/ProductScope.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Cube;
using Wdc.Cube.Remote;
using WdcStore.Scopes.Home.ProductDetail;

namespace WdcStore.Scopes.Wire;

/// <summary>How a ProductScope travels to the client of a remote host, whose component 48b693f67410 draws it.</summary>
public sealed class ProductScopeWire : ScopeWire<ProductScope>
{
    public override string Vid => "48b693f67410";

    public override IReadOnlyList<WireEvent> Events { get; } =
    [
        new(1, "OnAddToCart", FormParam.Int32("p.quantity")),
        new(2, "OnBack"),
    ];

    public override ProductScope Create() => new();

    public override void Write(ProductScope scope, ScopeWriter json)
    {
        json.Int64("productId", scope.ProductId);
        json.Text("name", scope.Name);
        json.Texts("descriptionItems", scope.DescriptionItems);
        json.Text("priceLabel", scope.PriceLabel);
        json.Text("imageUrl", scope.ImageUrl);
        json.Message("errorMessage", scope.ErrorMessage);
    }

    public override void Read(ProductScope scope, ScopeReader json)
    {
        scope.ProductId = json.Int64("productId") ?? 0;
        scope.Name = json.Text("name") ?? string.Empty;
        scope.DescriptionItems = json.Texts("descriptionItems") ?? [];
        scope.PriceLabel = json.Text("priceLabel") ?? string.Empty;
        scope.ImageUrl = json.Text("imageUrl") ?? string.Empty;
        scope.ErrorMessage = json.Message("errorMessage");
    }

    public override void Bind(ProductScope scope, IRemoteView view)
    {
        scope.OnAddToCart = quantity => view.Send(1, form => form.Int32("p.quantity", quantity));
        scope.OnBack = () => view.Send(2);
    }

    // <custom-code>
    // </custom-code>
}
