using System.Runtime.CompilerServices;
using Wdc.Generators;

namespace Wdc.Cube.Remote.Conformance;

/// <summary>How the conformance application's scopes travel: the vids and fields the shared fixtures expect.</summary>
public static class ConformanceScopes
{
    private const string Namespace = "Wdc.Cube.Remote.Conformance";

    /// <summary>Where the wires are, in this project's folder.</summary>
    public static WireLayout Layout() => new("ConformanceScopes.cs", Path.Combine(Folder(), "Wire"), Namespace + ".Wire", "ConformanceWires");

    /// <summary>The fixtures of <paramref name="side"/> (<c>host</c> or <c>client</c>), as copied next to the tests.</summary>
    public static IReadOnlyList<string> Fixtures(string side) =>
        [.. Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "Fixtures", side), "*.json").Order(StringComparer.Ordinal)];

    private static string Folder([CallerFilePath] string here = "") => Path.GetDirectoryName(here)!;

    public static ScopeModel Describe()
    {
        var model = new ScopeModel();

        model.Scope("ConformanceScope", vid: "c0ffee000001", Namespace)
            .Field("Count", WireType.Int32)
            .Views("Rows", of: "ConformanceRowScope")
            .Action("OnIncrement", code: 1)
            .Action("OnAdd", code: 2, Param.Text("p.label"));

        model.Scope("ConformanceRowScope", vid: "c0ffee000002", Namespace)
            .Field("Label", WireType.Text)
            .Action("OnRemove", code: 1);

        return model;
    }
}
