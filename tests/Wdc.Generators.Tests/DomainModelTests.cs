namespace Wdc.Generators.Tests;

public sealed class DomainModelTests
{
    private static readonly CodeLayout s_layout = new("Model.cs", "domain", "Shop.Domain", "persistence", "Shop.Persistence");

    private static DomainModel Notes(Action<EntityDefinition>? more = null)
    {
        var model = new DomainModel();
        var note = model.Entity("Note", group: "Notes", table: "note", alias: "no")
            .Key("Id", FieldType.Int64, generated: true)
            .Field("CreatedAt", FieldType.Instant)
            .Ordering("OldestFirst", SortColumn.Asc("Id"));
        more?.Invoke(note);
        return model;
    }

    private static string Content(IReadOnlyList<GeneratedFile> files, string name) =>
        files.Single(f => Path.GetFileName(f.Path) == name).Content;

    [Fact]
    public void ANewEntity_GetsItsFiveFiles_WithEmptyCustomAreas()
    {
        var files = Notes().Render(s_layout, _ => null);

        Assert.Equal(["Note.cs", "NoteCriteria.cs", "NoteOrderBy.cs", "INoteRepository.cs", "NoteRepository.cs"],
            files.Select(f => Path.GetFileName(f.Path)));
        Assert.Contains(".Column(\"createdAt\", \"created_at\")", Content(files, "NoteRepository.cs"), StringComparison.Ordinal);
        Assert.Contains("    // <custom-code>\n    // </custom-code>\n}\n", Content(files, "Note.cs"), StringComparison.Ordinal);
        Assert.DoesNotContain("custom-code", Content(files, "NoteOrderBy.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void WhatIsInACustomArea_SurvivesAChangeOfTheDescription()
    {
        const string Custom = "    public bool IsNew => Id is null;\n\n    // kept as written";
        var first = Content(Notes().Render(s_layout, _ => null), "Note.cs")
            .Replace("    // <custom-code>\n", $"    // <custom-code>\n{Custom}\n", StringComparison.Ordinal);

        var next = Notes(note => note.Field("Title", FieldType.Text))
            .Render(s_layout, path => Path.GetFileName(path) == "Note.cs" ? first.ReplaceLineEndings("\r\n") : null);

        var entity = Content(next, "Note.cs");
        Assert.Contains("public string? Title { get; set; }", entity, StringComparison.Ordinal);
        Assert.Contains($"    // <custom-code>\n{Custom}\n    // </custom-code>\n", entity, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("public sealed class Note;\n", "was not generated")]
    [InlineData("// Generated from Model.cs\npublic sealed class Note { }\n", "restore the marks")]
    [InlineData("// Generated from Model.cs\n// <custom-code>\nint x;\n", "restore the marks")]
    public void AFileThatWouldLoseCode_IsNotWrittenOver(string existing, string reason)
    {
        var error = Assert.Throws<ModelException>(() =>
            Notes().Render(s_layout, path => Path.GetFileName(path) == "Note.cs" ? existing : null));

        Assert.Contains(reason, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Writing_TouchesOnlyWhatChanged_AndNothingWhenOneFileIsRefused()
    {
        var directory = Directory.CreateTempSubdirectory("wdc-generators-");
        try
        {
            var layout = new CodeLayout("Model.cs", Path.Combine(directory.FullName, "domain"), "Shop.Domain",
                Path.Combine(directory.FullName, "persistence"), "Shop.Persistence");

            Assert.Equal(5, Notes().Write(layout).Count);
            Assert.Empty(Notes().Write(layout));

            var repository = Path.Combine(layout.PersistenceDirectory, "NoteRepository.cs");
            File.WriteAllText(repository, "// written by hand\n");
            var entity = Path.Combine(layout.DomainDirectory, "Notes", "Note.cs");
            var before = File.ReadAllText(entity);

            Assert.Throws<ModelException>(() => Notes(note => note.Field("Title", FieldType.Text)).Write(layout));
            Assert.Equal(before, File.ReadAllText(entity));
            Assert.Equal("// written by hand\n", File.ReadAllText(repository));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public void AMistakeInTheDescription_SaysWhatIsWrong()
    {
        Refused(n => n.Reference("Owner", to: "User", column: "owner_id"), "No entity named User");
        Refused(n => n.Collection("Tags", of: "Tag", column: "note_id"), "No entity named Tag");
        Refused(n => n.Filter("Title", Match.Text), "no field named Title");
        Refused(n => n.Filter("CreatedAt", Match.Text), "is not text");
        Refused(n => n.Ordering("ByTitle", SortColumn.Asc("Title")), "no field named Title");
        Refused(n => n.Field("CreatedAt", FieldType.Instant), "two fields named CreatedAt");

        var keyless = new DomainModel();
        keyless.Entity("Tag", "Notes", "tag", "tg").Field("Name", FieldType.Text);
        Assert.Contains("no key", Assert.Throws<ModelException>(() => keyless.Render(s_layout, _ => null)).Message,
            StringComparison.Ordinal);
        Assert.Throws<ModelException>(() => Notes().Entity("Note", "Notes", "note", "no"));

        static void Refused(Action<EntityDefinition> mistake, string reason)
        {
            var error = Assert.Throws<ModelException>(() => Notes(mistake).Render(s_layout, _ => null));
            Assert.Contains(reason, error.Message, StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData("amountBefore", "amount_before")]
    [InlineData("Id", "id")]
    [InlineData("UserName", "user_name")]
    [InlineData("URLPath", "url_path")]
    public void Columns_AreInSnakeCase(string field, string column) => Assert.Equal(column, Naming.Snake(field));
}
