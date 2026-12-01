namespace Wdc.Generators.Tests;

/// <summary>How the sample's scopes travel: every wire type, child views, and events with and without a form.</summary>
internal static class SampleScopes
{
    public const string Namespace = "Wdc.Generators.Tests.Sample.Screens";

    public static WireLayout Layout(string sample) =>
        new("SampleScopes.cs", Path.Combine(sample, "Wire"), "Wdc.Generators.Tests.Sample.Wire", "SampleWires");

    public static ScopeModel Describe()
    {
        var model = new ScopeModel();

        model.Value("Badge", Namespace)
            .Field("Label", WireType.Text)
            .Field("Hint", WireType.Message)
            .Field("Color", WireType.Enum("Color", "Wdc.Generators.Tests.Sample.Domain"));

        model.Scope("BoardScope", vid: "0a0b0c0d0e01", Namespace)
            .Field("Title", WireType.Text)
            .Field("Nickname", WireType.Text.Optional)
            .Field("Count", WireType.Int32)
            .Field("Total", WireType.Int64)
            .Field("Ratio", WireType.Double.Optional)
            .Field("Price", WireType.Decimal)
            .Field("Done", WireType.Boolean)
            .Field("Since", WireType.Date.Optional)
            .Field("Updated", WireType.Instant.Optional)
            .Field("Color", WireType.Enum("Color", "Wdc.Generators.Tests.Sample.Domain"))
            .Field("Notice", WireType.Message)
            .Field("Tags", WireType.ListOf(WireType.Text))
            .Field("Notes", WireType.ListOf(WireType.Message))
            .Field("Badge", WireType.Value("Badge"))
            .Field("Badges", WireType.ListOf(WireType.Value("Badge")))
            .View("Body")
            .View("Selected", of: "RowScope")
            .Views("Rows", of: "RowScope")
            .Action("OnRefresh", code: 1)
            .Action("OnRename", code: 2, Param.Text("p.title"))
            .Action("OnSignIn", code: 3, Param.Text("p.userName"), Param.Secret("p.password"))
            .Action("OnMove", code: 4, Param.Int64("p.rowId"), Param.Int32("p.position"), Param.Boolean("p.after"));

        model.Scope("RowScope", vid: "0a0b0c0d0e02", Namespace)
            .Field("Label", WireType.Text)
            .Field("Amount", WireType.Int64)
            .Action("OnRemove", code: 1)
            .Action("OnWeigh", code: 2, Param.Double("p.weight"));

        return model;
    }
}
