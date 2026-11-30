using Wdc.Generators;

namespace Wdc.Cube.Remote.Server.Tests;

/// <summary>How the conformance application's scopes travel: the vids and fields the shared fixtures expect.</summary>
internal static class ConformanceScopes
{
    private const string Namespace = "Wdc.Cube.Remote.Server.Tests.App";

    public static WireLayout Layout(string folder) =>
        new("ConformanceScopes.cs", Path.Combine(folder, "App", "Wire"), Namespace + ".Wire", "ConformanceWires");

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
