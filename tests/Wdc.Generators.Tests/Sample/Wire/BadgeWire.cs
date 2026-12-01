// Generated from Metadata/values/Badge.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Cube.Remote;
using Wdc.Generators.Tests.Sample.Domain;
using Wdc.Generators.Tests.Sample.Screens;

namespace Wdc.Generators.Tests.Sample.Wire;

/// <summary>How a Badge travels, inside the scopes that hold it.</summary>
public static class BadgeWire
{
    public static void Write(ScopeWriter json, Badge value)
    {
        json.Text("label", value.Label);
        json.Message("hint", value.Hint);
        json.Enum<Color>("color", value.Color);
    }

    public static Badge Read(ScopeReader json) => new(
        json.Text("label") ?? string.Empty,
        json.Message("hint"),
        json.Enum<Color>("color") ?? default);

    // <custom-code>
    // </custom-code>
}
