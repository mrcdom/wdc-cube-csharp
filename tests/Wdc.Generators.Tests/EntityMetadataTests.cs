namespace Wdc.Generators.Tests;

/// <summary>The entities read from their metadata files, and the files written from them.</summary>
public sealed class EntityMetadataTests
{
    private const string Target = """
        {
          "format": 1,
          "source": "meta",
          "domain": { "directory": "domain", "namespace": "Shop.Domain" },
          "persistence": { "directory": "persistence", "namespace": "Shop.Persistence" }
        }
        """;

    // A note with a key, one field and its orderings (one by default); "more" adds properties to the file.
    private static string Note(string more = "", string orderings = """[ { "name": "OLDEST_FIRST", "by": ["id"] } ]""") => $$"""
        {
          "format": 1,
          "entity": "Note",
          "module": "notes",
          "table": "note",
          "alias": "no",
          "key": { "name": "id", "type": "int64", "generated": true },
          "fields": [ { "name": "createdAt", "type": "instant" } ],
          {{more}}
          "orderings": {{orderings}}
        }
        """;

    private static IReadOnlyList<GeneratedFile> Render(string note, Func<string, string?>? read = null, string target = Target) =>
        CodeGenerator.Render(Folder(("entities/Note.json", note), ("targets/csharp.json", target)), read ?? (_ => null));

    private static MetadataFolder Folder(params (string Path, string Json)[] files) =>
        new("meta", files.ToDictionary(f => f.Path, f => f.Json));

    private static string Content(IReadOnlyList<GeneratedFile> files, string name) =>
        files.Single(f => Path.GetFileName(f.Path) == name).Content;

    [Fact]
    public void ANewEntity_GetsItsFiveFiles_WithEmptyCustomAreas()
    {
        var files = Render(Note());

        Assert.Equal(["Note.cs", "NoteCriteria.cs", "NoteOrderBy.cs", "INoteRepository.cs", "NoteRepository.cs"],
            files.Select(f => Path.GetFileName(f.Path)));
        Assert.EndsWith(Path.Combine("domain", "Notes", "Note.cs"), files[0].Path, StringComparison.Ordinal);
        Assert.StartsWith("// Generated from meta/entities/Note.json: change the description there.\n", files[0].Content,
            StringComparison.Ordinal);
        Assert.Contains(".Column(\"createdAt\", \"created_at\")", Content(files, "NoteRepository.cs"), StringComparison.Ordinal);
        Assert.Contains("    // <custom-code>\n    // </custom-code>\n}\n", Content(files, "Note.cs"), StringComparison.Ordinal);
        Assert.DoesNotContain("custom-code", Content(files, "NoteOrderBy.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void TheNames_TakeTheirCSharpForms()
    {
        var files = Render(Note(
            """
            "filters": [ { "name": "createdAt", "match": "comparable" } ],
            """,
            """[ { "name": "MOST_RECENT_FIRST", "by": ["-createdAt", "-id"] } ]"""));

        Assert.Contains("public DateTimeOffset? CreatedAt { get; set; }", Content(files, "Note.cs"), StringComparison.Ordinal);
        Assert.Contains("CreatedAt = Comparable(ValueKinds.Instant, \"createdAt\");", Content(files, "NoteCriteria.cs"),
            StringComparison.Ordinal);
        Assert.Contains("    MostRecentFirst,\n", Content(files, "NoteOrderBy.cs"), StringComparison.Ordinal);
        Assert.Contains("_ => [SortSpec.Desc(\"created_at\"), SortSpec.Desc(\"id\")], // MostRecentFirst",
            Content(files, "NoteRepository.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void TheDocumentation_IsMarkdown_WrittenAsCSharpDocumentation()
    {
        var files = Render(Note("""
            "docs": { "entity": "A note. See [NoteCriteria] and `a < b && c`; [not a link." },
            """));

        Assert.Contains("/// <summary>A note. See <see cref=\"NoteCriteria\"/> and <c>a &lt; b &amp;&amp; c</c>; [not a link.</summary>",
            Content(files, "Note.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void TheCSharpBlock_AddsTheUsingsOfACustomArea_AndOtherLanguagesAreLeftAlone()
    {
        var files = Render(Note("""
            "csharp": { "usings": { "repository": ["System.Globalization"] } },
            "kotlin": { "anything": "the Kotlin generator reads it" },
            """));

        Assert.Contains("using System.Globalization;", Content(files, "NoteRepository.cs"), StringComparison.Ordinal);
        Assert.DoesNotContain("System.Globalization", Content(files, "Note.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void WhatIsInACustomArea_SurvivesAChangeOfTheDescription()
    {
        const string Custom = "    public bool IsNew => Id is null;\n\n    // kept as written";
        var first = Content(Render(Note()), "Note.cs")
            .Replace("    // <custom-code>\n", $"    // <custom-code>\n{Custom}\n", StringComparison.Ordinal);

        var next = Render(
            Note().Replace("""[ { "name": "createdAt", "type": "instant" } ]""",
                """[ { "name": "createdAt", "type": "instant" }, { "name": "title", "type": "text" } ]""", StringComparison.Ordinal),
            path => Path.GetFileName(path) == "Note.cs" ? first.ReplaceLineEndings("\r\n") : null);

        var entity = Content(next, "Note.cs");
        Assert.Contains("public string? Title { get; set; }", entity, StringComparison.Ordinal);
        Assert.Contains($"    // <custom-code>\n{Custom}\n    // </custom-code>\n", entity, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("public sealed class Note;\n", "was not generated")]
    [InlineData("// Generated from meta/entities/Note.json\npublic sealed class Note { }\n", "restore the marks")]
    [InlineData("// Generated from meta/entities/Note.json\n// <custom-code>\nint x;\n", "restore the marks")]
    public void AFileThatWouldLoseCode_IsNotWrittenOver(string existing, string reason)
    {
        var error = Assert.Throws<ModelException>(() =>
            Render(Note(), path => Path.GetFileName(path) == "Note.cs" ? existing : null));

        Assert.Contains(reason, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Writing_TouchesOnlyWhatChanged_AndNothingWhenOneFileIsRefused()
    {
        var directory = Directory.CreateTempSubdirectory("wdc-generators-");
        try
        {
            var metadata = Path.Combine(directory.FullName, "meta");
            Directory.CreateDirectory(Path.Combine(metadata, "entities"));
            Directory.CreateDirectory(Path.Combine(metadata, "targets"));
            File.WriteAllText(Path.Combine(metadata, "targets", "csharp.json"),
                Target.Replace("\"directory\": \"", "\"directory\": \"../", StringComparison.Ordinal));
            var note = Path.Combine(metadata, "entities", "Note.json");
            File.WriteAllText(note, Note());

            Assert.Equal(5, CodeGenerator.Write(metadata).Count);
            Assert.Empty(CodeGenerator.Write(metadata));

            var repository = Path.Combine(directory.FullName, "persistence", "NoteRepository.cs");
            File.WriteAllText(repository, "// written by hand\n");
            var entity = Path.Combine(directory.FullName, "domain", "Notes", "Note.cs");
            var before = File.ReadAllText(entity);
            File.WriteAllText(note, Note("""
                "docs": { "entity": "Changed." },
                """));

            Assert.Throws<ModelException>(() => CodeGenerator.Write(metadata));
            Assert.Equal(before, File.ReadAllText(entity));
            Assert.Equal("// written by hand\n", File.ReadAllText(repository));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Theory]
    [InlineData("""  "references": [ { "name": "owner", "to": "User", "column": "owner_id" } ],""",
        "meta/entities/Note.json: owner points at User, and no entity named User is described.")]
    [InlineData("""  "collections": [ { "name": "tags", "of": "Tag", "column": "note_id" } ],""", "no entity named Tag")]
    [InlineData("""  "filters": [ { "name": "title", "match": "text" } ],""", "there is no field named title")]
    [InlineData("""  "filters": [ { "name": "createdAt", "match": "text" } ],""", "matches text, but its value is not text")]
    [InlineData("""  "filters": [ { "name": "createdAt", "match": "like" } ],""", "filters[0].match is \"like\"")]
    [InlineData("""  "filters": [ { "name": "title", "match": "text", "custom": true } ],""", "filters[0].type is missing")]
    [InlineData("""  "filters": [ { "name": "id", "match": "equality", "type": "int64" } ],""", "is only for a custom filter")]
    [InlineData("""  "fields2": [],""", "meta/entities/Note.json: fields2 is not a property known here.")]
    [InlineData("""  "docs": { "entity": "a `code that never closes" },""", "docs.entity a ` is never closed.")]
    [InlineData("""  "docs": { "summary": "x" },""", "docs.summary is not a property known here.")]
    [InlineData("""  "csharp": { "usings": { "view": ["X"] } },""", "csharp.usings.view is not a generated type")]
    public void AMistakeInTheMetadata_SaysWhereAndWhat(string more, string reason)
    {
        var error = Assert.Throws<ModelException>(() => Render(Note(more)));

        Assert.Contains(reason, error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("\"createdAt\", \"type\": \"instant\"", "\"createdAt\", \"type\": \"datetime\"", "fields[0].type is \"datetime\"")]
    [InlineData("\"createdAt\", \"type\": \"instant\"", "\"CreatedAt\", \"type\": \"instant\"", "is named in camel case, as it travels")]
    [InlineData("\"createdAt\", \"type\": \"instant\"", "\"createdAt\", \"type\": \"enum:Mood\"", "add it to \"enums\" in targets/csharp.json")]
    [InlineData("\"OLDEST_FIRST\"", "\"OldestFirst\"", "an ordering is named as on the wire")]
    [InlineData("\"by\": [\"id\"]", "\"by\": []", "orderings[0].by is missing or empty")]
    [InlineData("\"by\": [\"id\"]", "\"by\": [\"title\"]", "there is no field named title")]
    [InlineData("\"format\": 1", "\"format\": 2", "format is 2: this generator reads format 1.")]
    [InlineData("\"entity\": \"Note\"", "\"entity\": \"Memo\"", "name it Memo.json")]
    [InlineData("\"module\": \"notes\"", "\"module\": \"Notes\"", "names in camel case, separated by \"/\"")]
    [InlineData("\"key\": { \"name\": \"id\", \"type\": \"int64\", \"generated\": true },", "", "key is missing")]
    [InlineData("\"createdAt\", \"type\": \"instant\" }", "\"createdAt\", \"type\": \"instant\" }, { \"name\": \"createdAt\", \"type\": \"text\" }",
        "there are two fields named createdAt")]
    public void AMistakeInTheEntity_SaysWhereAndWhat(string original, string mistake, string reason)
    {
        var error = Assert.Throws<ModelException>(() => Render(Note().Replace(original, mistake, StringComparison.Ordinal)));

        Assert.Contains(reason, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AFolderWithoutItsTarget_OrWithAnotherVersion_IsRefused()
    {
        var missing = Assert.Throws<ModelException>(() =>
            CodeGenerator.Render(Folder(("entities/Note.json", Note())), _ => null));
        Assert.Contains("csharp.json is missing", missing.Message, StringComparison.Ordinal);

        var typo = Assert.Throws<ModelException>(() => Render(Note(), target: Target.Replace("\"source\"", "\"sources\"", StringComparison.Ordinal)));
        Assert.Contains("targets/csharp.json: source is missing.", typo.Message, StringComparison.Ordinal);

        Assert.Contains("not valid JSON", Assert.Throws<ModelException>(() => Render("{ \"format\": 1, ")).Message,
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("amountBefore", "amount_before")]
    [InlineData("Id", "id")]
    [InlineData("UserName", "user_name")]
    [InlineData("URLPath", "url_path")]
    public void Columns_AreInSnakeCase(string field, string column) => Assert.Equal(column, Naming.Snake(field));

    [Theory]
    [InlineData("OLDEST_FIRST", "OldestFirst")]
    [InlineData("NAME_A_TO_Z", "NameAToZ")]
    [InlineData("TOP10", "Top10")]
    public void Orderings_GoFromTheirWireNamesToEnumMembers_AndBack(string wire, string member)
    {
        Assert.Equal(member, Naming.PascalFromWire(wire));
        Assert.Equal(wire, Naming.Wire(member));
    }
}
