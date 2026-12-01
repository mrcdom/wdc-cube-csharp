// Generated from Metadata/scopes: change the description there.
// In this file, only the custom area is kept.
using Wdc.Cube.Remote;

namespace Wdc.Generators.Tests.Sample.Wire;

/// <summary>The wires of every scope described in Metadata/scopes.</summary>
public static class SampleWires
{
    public static WireCatalog Catalog { get; } = new(
    [
        new BoardScopeWire(),
        new RowScopeWire(),
    ]);

    // <custom-code>
    // </custom-code>
}
