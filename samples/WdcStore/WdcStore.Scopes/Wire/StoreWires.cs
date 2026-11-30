// Generated from WdcStore.Generators/StoreScopes.cs: change the description there.
// In this file, only the custom area is kept.
using Wdc.Cube.Remote;

namespace WdcStore.Scopes.Wire;

/// <summary>The wires of every scope described in WdcStore.Generators/StoreScopes.cs.</summary>
public static class StoreWires
{
    public static WireCatalog Catalog { get; } = new(
    [
        new RootScopeWire(),
        new LoginScopeWire(),
        new HomeScopeWire(),
        new ProductsPanelScopeWire(),
        new PurchasesPanelScopeWire(),
        new ProductScopeWire(),
        new CartLineScopeWire(),
        new CartScopeWire(),
        new ReceiptScopeWire(),
        new AdminScopeWire(),
        new AmendLineScopeWire(),
        new AmendScopeWire(),
    ]);

    // <custom-code>
    // </custom-code>
}
