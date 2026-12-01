// Generated from WdcStore.Generators/Metadata/values/AdminPurchaseRow.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Cube.Remote;
using WdcStore.Scopes.Home.Admin;

namespace WdcStore.Scopes.Wire;

/// <summary>How a AdminPurchaseRow travels, inside the scopes that hold it.</summary>
public static class AdminPurchaseRowWire
{
    public static void Write(ScopeWriter json, AdminPurchaseRow value)
    {
        json.Int64("id", value.Id);
        json.Message("numberLabel", value.NumberLabel);
        json.Text("customerLabel", value.CustomerLabel);
        json.Message("dateLabel", value.DateLabel);
        json.Text("itemsLabel", value.ItemsLabel);
        json.Text("totalLabel", value.TotalLabel);
        json.Boolean("corrected", value.Corrected);
    }

    public static AdminPurchaseRow Read(ScopeReader json) => new(
        json.Int64("id") ?? 0,
        json.Message("numberLabel"),
        json.Text("customerLabel") ?? string.Empty,
        json.Message("dateLabel"),
        json.Text("itemsLabel") ?? string.Empty,
        json.Text("totalLabel") ?? string.Empty,
        json.Boolean("corrected") ?? false);

    // <custom-code>
    // </custom-code>
}
