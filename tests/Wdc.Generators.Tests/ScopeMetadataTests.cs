namespace Wdc.Generators.Tests;

/// <summary>The scopes and values read from their metadata files, what they refuse, and the wires written from them.</summary>
public sealed class ScopeMetadataTests
{
    private const string Target = """
        {
          "format": 1,
          "source": "meta",
          "scopes": { "namespace": "App" },
          "wires": { "directory": "wire", "namespace": "App.Wire", "catalog": "AppWires" }
        }
        """;

    // A scope with one field; "fields" and "actions" replace them, "more" adds properties to the file.
    private static string Scope(string name = "AScope", string vid = "000000000001", string fields = """[ { "name": "title", "type": "text" } ]""",
        string actions = "[]", string more = "") => $$"""
        {
          "format": 1,
          "scope": "{{name}}",
          "vid": "{{vid}}",
          {{more}}
          "fields": {{fields}},
          "actions": {{actions}}
        }
        """;

    private static IReadOnlyList<GeneratedFile> Render(params (string Path, string Json)[] files) =>
        CodeGenerator.Render(new MetadataFolder("meta", files.Append((Path: "targets/csharp.json", Json: Target)).ToDictionary(f => f.Path, f => f.Json)),
            _ => null);

    private static string Refused(params (string Path, string Json)[] files) =>
        Assert.Throws<ModelException>(() => Render(files)).Message;

    private static string Content(IReadOnlyList<GeneratedFile> files, string name) =>
        files.Single(f => Path.GetFileName(f.Path) == name).Content;

    [Fact]
    public void AScope_GetsItsWire_AndTheCatalogListsIt()
    {
        var files = Render(("scopes/AScope.json", Scope(more: "\"module\": \"home/cart\",")));

        Assert.Equal(["AScopeWire.cs", "AppWires.cs"], files.Select(f => Path.GetFileName(f.Path)));
        var wire = Content(files, "AScopeWire.cs");
        Assert.StartsWith("// Generated from meta/scopes/AScope.json: change the description there.\n", wire, StringComparison.Ordinal);
        Assert.Contains("using App.Home.Cart;", wire, StringComparison.Ordinal);
        Assert.Contains("        scope.Title = json.Text(\"title\") ?? string.Empty;", wire, StringComparison.Ordinal);
        Assert.Contains("        new AScopeWire(),", Content(files, "AppWires.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void TheTypes_TakeTheirCSharpForms()
    {
        var files = Render(
            ("scopes/AScope.json", Scope(fields: """
                [
                  { "name": "nickname", "type": "text?" },
                  { "name": "cards", "type": "list<Card>" },
                  { "name": "rows", "type": "views<RowScope>" },
                  { "name": "body", "type": "view" }
                ]
                """)),
            ("scopes/RowScope.json", Scope("RowScope", "000000000002")),
            ("values/Card.json", """{ "format": 1, "value": "Card", "fields": [ { "name": "label", "type": "text" } ] }"""));

        var wire = Content(files, "AScopeWire.cs");
        Assert.Contains("scope.Nickname = json.Text(\"nickname\");", wire, StringComparison.Ordinal);
        Assert.Contains("scope.Cards = json.Values(\"cards\", CardWire.Read) ?? [];", wire, StringComparison.Ordinal);
        Assert.Contains("scope.Rows.Assign(json.Views<RowScope>(\"rows\") ?? []);", wire, StringComparison.Ordinal);
        Assert.Contains("scope.Body = json.View<Scope>(\"body\");", wire, StringComparison.Ordinal);
        Assert.Contains("public static Card Read(ScopeReader json) => new(", Content(files, "CardWire.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void AnArgument_KeepsTheLastPartOfItsName_AndAvoidsKeywords()
    {
        var files = Render(("scopes/AScope.json", Scope(actions: """
            [ { "name": "onPick", "code": 1, "params": [
                { "name": "p.class", "type": "text" }, { "name": "p.view", "type": "int32" }, { "name": "x.view", "type": "int32" } ] } ]
            """)));

        Assert.Contains("scope.OnPick = (classValue, viewValue, viewValue2) => view.Send(1", Content(files, "AScopeWire.cs"),
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("0A0B0C0D0E0F")]
    [InlineData("0a0b0c")]
    [InlineData("0a0b0c0d0e0g")]
    public void AVid_IsTwelveLowercaseHexDigits(string vid) =>
        Assert.Contains("vid is", Refused(("scopes/AScope.json", Scope(vid: vid))), StringComparison.Ordinal);

    [Fact]
    public void TwoScopes_CannotShareAVid() =>
        Assert.Contains("have the same vid, 000000000001",
            Refused(("scopes/AScope.json", Scope()), ("scopes/BScope.json", Scope("BScope"))), StringComparison.Ordinal);

    [Fact]
    public void AnEventCode_IsUsedOncePerScope() =>
        Assert.Contains("there are two event codes named 1", Refused(("scopes/AScope.json", Scope(actions: """
            [ { "name": "onA", "code": 1 }, { "name": "onB", "code": 1 } ]
            """))), StringComparison.Ordinal);

    [Fact]
    public void AChildView_IsOfADescribedScope() =>
        Assert.Contains("rows is a view of RowScope, and no scope named RowScope is described",
            Refused(("scopes/AScope.json", Scope(fields: """[ { "name": "rows", "type": "views<RowScope>" } ]"""))),
            StringComparison.Ordinal);

    [Fact]
    public void AValue_IsDescribed() =>
        Assert.Contains("no value named Card is described",
            Refused(("scopes/AScope.json", Scope(fields: """[ { "name": "card", "type": "Card" } ]"""))), StringComparison.Ordinal);

    [Fact]
    public void AField_DoesNotGoAsTheIdOfTheView() =>
        Assert.Contains("the id of the view",
            Refused(("scopes/AScope.json", Scope(fields: """[ { "name": "id", "type": "int64" } ]"""))), StringComparison.Ordinal);

    [Theory]
    [InlineData("list<int32>", "a list holds texts, messages or values")]
    [InlineData("list<text?>", "a list holds texts, messages or values")]
    [InlineData("message?", "may always be absent")]
    [InlineData("integer", "fields[0].type is \"integer\"")]
    [InlineData("enum:Mood", "add it to \"enums\" in targets/csharp.json")]
    public void AWrongType_SaysWhereAndWhat(string type, string reason) =>
        Assert.Contains(reason, Refused(("scopes/AScope.json", Scope(fields: $$"""[ { "name": "x", "type": "{{type}}" } ]"""))),
            StringComparison.Ordinal);

    [Fact]
    public void AValue_HoldsNoViews_AndHasFields()
    {
        Assert.Contains("a value holds no views", Refused(("values/Card.json",
            """{ "format": 1, "value": "Card", "fields": [ { "name": "body", "type": "view" } ] }""")), StringComparison.Ordinal);
        Assert.Contains("a value has at least one field", Refused(("values/Card.json",
            """{ "format": 1, "value": "Card", "fields": [] }""")), StringComparison.Ordinal);
    }

    [Fact]
    public void AFormValue_HasAKnownType_AndAnUnknownPropertyIsRefused()
    {
        Assert.Contains("params[0].type is \"secret2\"", Refused(("scopes/AScope.json", Scope(actions: """
            [ { "name": "onA", "code": 1, "params": [ { "name": "p.a", "type": "secret2" } ] } ]
            """))), StringComparison.Ordinal);
        Assert.Contains("actions[0].cod is not a property known here", Refused(("scopes/AScope.json", Scope(actions: """
            [ { "name": "onA", "code": 1, "cod": 2 } ]
            """))), StringComparison.Ordinal);
    }

    [Fact]
    public void ScopesWithoutTheirPlaceInTheTarget_AreRefused()
    {
        var folder = new MetadataFolder("meta", new Dictionary<string, string>
        {
            ["scopes/AScope.json"] = Scope(),
            ["targets/csharp.json"] = """{ "format": 1, "source": "meta" }""",
        });

        Assert.Contains("scopes is missing", Assert.Throws<ModelException>(() => CodeGenerator.Render(folder, _ => null)).Message,
            StringComparison.Ordinal);
    }
}
