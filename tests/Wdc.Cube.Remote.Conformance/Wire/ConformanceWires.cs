// Generated from Metadata/scopes: change the description there.
// In this file, only the custom area is kept.
namespace Wdc.Cube.Remote.Conformance.Wire;

/// <summary>The wires of every scope described in Metadata/scopes.</summary>
public static class ConformanceWires
{
    public static WireCatalog Catalog { get; } = new(
    [
        new ConformanceRowScopeWire(),
        new ConformanceScopeWire(),
    ]);

    // <custom-code>
    // </custom-code>
}
