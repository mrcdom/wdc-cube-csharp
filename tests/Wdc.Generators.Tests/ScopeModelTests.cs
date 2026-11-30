namespace Wdc.Generators.Tests;

/// <summary>What a description of scopes refuses.</summary>
public sealed class ScopeModelTests
{
    private static readonly WireLayout s_layout = new("Scopes.cs", "Wire", "App.Wire", "AppWires");

    [Theory]
    [InlineData("0A0B0C0D0E0F")]
    [InlineData("0a0b0c")]
    [InlineData("0a0b0c0d0e0g")]
    public void AVid_IsTwelveLowercaseHexDigits(string vid) =>
        Assert.Throws<ModelException>(() => new ScopeModel().Scope("AScope", vid, "App"));

    [Fact]
    public void TwoScopes_CannotShareAVid()
    {
        var model = new ScopeModel();
        model.Scope("AScope", "000000000001", "App");
        model.Scope("BScope", "000000000001", "App");
        Assert.Contains("vid", Render(model), StringComparison.Ordinal);
    }

    [Fact]
    public void AnEventCode_IsUsedOncePerScope()
    {
        var model = new ScopeModel();
        model.Scope("AScope", "000000000001", "App").Action("OnA", 1).Action("OnB", 1);
        Assert.Contains("event code", Render(model), StringComparison.Ordinal);
    }

    [Fact]
    public void AChildView_IsOfADescribedScope()
    {
        var model = new ScopeModel();
        model.Scope("AScope", "000000000001", "App").Views("Rows", of: "RowScope");
        Assert.Contains("RowScope", Render(model), StringComparison.Ordinal);
    }

    [Fact]
    public void AValue_IsDescribed()
    {
        var model = new ScopeModel();
        model.Scope("AScope", "000000000001", "App").Field("Card", WireType.Value("Card"));
        Assert.Contains("Card", Render(model), StringComparison.Ordinal);
    }

    [Fact]
    public void AField_DoesNotGoAsTheIdOfTheView()
    {
        var model = new ScopeModel();
        model.Scope("AScope", "000000000001", "App").Field("Id", WireType.Int64);
        Assert.Contains("\"id\"", Render(model), StringComparison.Ordinal);
    }

    [Fact]
    public void AList_HoldsTextsMessagesOrValues() =>
        Assert.Throws<ModelException>(() => WireType.ListOf(WireType.Int32));

    [Fact]
    public void AnArgument_KeepsTheLastPartOfItsName_AndAvoidsKeywords()
    {
        var model = new ScopeModel();
        model.Scope("AScope", "000000000001", "App")
            .Action("OnPick", 1, Param.Text("p.class"), Param.Int32("p.view"), Param.Int32("x.view"));
        var wire = model.Render(s_layout, _ => null).Single(f => f.Path.EndsWith("AScopeWire.cs", StringComparison.Ordinal));
        Assert.Contains("(classValue, viewValue, viewValue2) => view.Send(1", wire.Content, StringComparison.Ordinal);
    }

    private static string Render(ScopeModel model) =>
        Assert.Throws<ModelException>(() => model.Render(s_layout, _ => null)).Message;
}
