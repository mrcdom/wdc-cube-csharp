// Generated from WdcStore.Generators/Metadata/scopes: change the description there.
// In this file, only the custom area is kept.
using Wdc.Cube.Remote;

namespace WdcStore.Scopes.Wire;

/// <summary>The wires of every scope described in WdcStore.Generators/Metadata/scopes.</summary>
public static class StoreWires
{
    public static WireCatalog Catalog { get; } = new(
    [
        new AdminScopeWire(),
        new AmendLineScopeWire(),
        new AmendScopeWire(),
        new CartLineScopeWire(),
        new CartScopeWire(),
        new HomeScopeWire(),
        new LoginScopeWire(),
        new ProductScopeWire(),
        new ProductsPanelScopeWire(),
        new PurchasesPanelScopeWire(),
        new ReceiptScopeWire(),
        new RootScopeWire(),
    ]);

    // <custom-code>
    // </custom-code>
}
