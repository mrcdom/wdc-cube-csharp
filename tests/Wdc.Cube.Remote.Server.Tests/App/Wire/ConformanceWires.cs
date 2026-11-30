// Generated from ConformanceScopes.cs: change the description there.
// In this file, only the custom area is kept.
namespace Wdc.Cube.Remote.Server.Tests.App.Wire;

/// <summary>The wires of every scope described in ConformanceScopes.cs.</summary>
public static class ConformanceWires
{
    public static WireCatalog Catalog { get; } = new(
    [
        new ConformanceScopeWire(),
        new ConformanceRowScopeWire(),
    ]);

    // <custom-code>
    // </custom-code>
}
