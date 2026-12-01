// Generated from WdcStore.Generators/Metadata/values/PurchaseCard.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Cube.Remote;
using WdcStore.Scopes.Home.Purchases;

namespace WdcStore.Scopes.Wire;

/// <summary>How a PurchaseCard travels, inside the scopes that hold it.</summary>
public static class PurchaseCardWire
{
    public static void Write(ScopeWriter json, PurchaseCard value)
    {
        json.Int64("id", value.Id);
        json.Message("dateLabel", value.DateLabel);
        json.Text("itemsLabel", value.ItemsLabel);
        json.Text("totalLabel", value.TotalLabel);
    }

    public static PurchaseCard Read(ScopeReader json) => new(
        json.Int64("id") ?? 0,
        json.Message("dateLabel"),
        json.Text("itemsLabel") ?? string.Empty,
        json.Text("totalLabel") ?? string.Empty);

    // <custom-code>
    // </custom-code>
}
