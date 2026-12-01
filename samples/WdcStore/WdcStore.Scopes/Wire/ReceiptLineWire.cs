// Generated from WdcStore.Generators/Metadata/values/ReceiptLine.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Cube.Remote;
using WdcStore.Scopes.Home.Receipt;

namespace WdcStore.Scopes.Wire;

/// <summary>How a ReceiptLine travels, inside the scopes that hold it.</summary>
public static class ReceiptLineWire
{
    public static void Write(ScopeWriter json, ReceiptLine value)
    {
        json.Text("description", value.Description);
        json.Int32("quantity", value.Quantity);
        json.Text("valueLabel", value.ValueLabel);
    }

    public static ReceiptLine Read(ScopeReader json) => new(
        json.Text("description") ?? string.Empty,
        json.Int32("quantity") ?? 0,
        json.Text("valueLabel") ?? string.Empty);

    // <custom-code>
    // </custom-code>
}
