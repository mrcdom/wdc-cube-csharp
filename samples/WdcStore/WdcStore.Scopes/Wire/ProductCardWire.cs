// Generated from WdcStore.Generators/Metadata/values/ProductCard.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Cube.Remote;
using WdcStore.Scopes.Home.Products;

namespace WdcStore.Scopes.Wire;

/// <summary>How a ProductCard travels, inside the scopes that hold it.</summary>
public static class ProductCardWire
{
    public static void Write(ScopeWriter json, ProductCard value)
    {
        json.Int64("id", value.Id);
        json.Text("name", value.Name);
        json.Text("priceLabel", value.PriceLabel);
        json.Text("imageUrl", value.ImageUrl);
    }

    public static ProductCard Read(ScopeReader json) => new(
        json.Int64("id") ?? 0,
        json.Text("name") ?? string.Empty,
        json.Text("priceLabel") ?? string.Empty,
        json.Text("imageUrl") ?? string.Empty);

    // <custom-code>
    // </custom-code>
}
