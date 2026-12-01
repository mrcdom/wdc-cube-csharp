using System.Runtime.CompilerServices;
using System.Text.Json;
using Json.Schema;

namespace Wdc.Generators.Tests;

/// <summary>
/// The JSON Schemas of the metadata (what an editor checks while the file is written) agree with what the generator
/// reads: every metadata file of the repository passes them, and what the generator refuses they refuse too.
/// </summary>
public sealed class MetadataSchemaTests
{
    private static readonly string s_root = RepositoryRoot();

    private static readonly JsonSchema s_entity = Schema("entity.schema.json");

    private static readonly JsonSchema s_scope = Schema("scope.schema.json");

    private static readonly JsonSchema s_value = Schema("value.schema.json");

    private static readonly JsonSchema s_target = Schema("csharp-target.schema.json");

    public static TheoryData<string> MetadataFiles()
    {
        var folders = new[]
        {
            Path.Combine("samples", "WdcStore", "WdcStore.Generators", "Metadata"),
            Path.Combine("tests", "Wdc.Generators.Tests", "Metadata"),
            Path.Combine("tests", "Wdc.Cube.Remote.Conformance", "Metadata"),
            Path.Combine("templates", "Wdc.Cube.Templates", "content", "cube-blazor", "metadata"),
        };
        var data = new TheoryData<string>();
        foreach (var file in folders.SelectMany(f => Directory.GetFiles(Path.Combine(s_root, f), "*.json", SearchOption.AllDirectories)))
        {
            data.Add(Path.GetRelativePath(s_root, file));
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(MetadataFiles))]
    public void EveryMetadataFile_PassesItsSchema(string file)
    {
        var folder = Path.GetFileName(Path.GetDirectoryName(file));
        var schema = folder switch
        {
            "targets" => s_target,
            "scopes" => s_scope,
            "values" => s_value,
            _ => s_entity,
        };

        AssertValid(schema, File.ReadAllText(Path.Combine(s_root, file)), file);
    }

    [Theory]
    [InlineData("\"type\": \"instant\"", "\"type\": \"datetime\"")]
    [InlineData("\"name\": \"createdAt\"", "\"name\": \"CreatedAt\"")]
    [InlineData("\"OLDEST_FIRST\"", "\"OldestFirst\"")]
    [InlineData("\"by\": [\"id\"]", "\"by\": []")]
    [InlineData("\"format\": 1", "\"format\": 2")]
    [InlineData("\"module\": \"notes\"", "\"module\": \"Notes\"")]
    [InlineData("\"fields\":", "\"fields2\":")]
    [InlineData("\"match\": \"comparable\" }", "\"match\": \"comparable\", \"type\": \"int64\" }")]
    [InlineData("\"match\": \"comparable\" }", "\"match\": \"comparable\", \"custom\": true }")]
    public void WhatTheGeneratorRefuses_TheSchemaRefusesToo(string original, string mistake)
    {
        const string Note = """
            {
              "format": 1,
              "entity": "Note",
              "module": "notes",
              "table": "note",
              "alias": "no",
              "key": { "name": "id", "type": "int64" },
              "fields": [ { "name": "createdAt", "type": "instant" } ],
              "filters": [ { "name": "createdAt", "match": "comparable" } ],
              "orderings": [ { "name": "OLDEST_FIRST", "by": ["id"] } ]
            }
            """;
        AssertValid(s_entity, Note, "the note");

        var wrong = Note.Replace(original, mistake, StringComparison.Ordinal);
        Assert.NotEqual(Note, wrong);
        Assert.False(Evaluate(s_entity, wrong).IsValid, $"The schema accepts {mistake}.");
    }

    [Theory]
    [InlineData("\"vid\": \"0a0b0c0d0e01\"", "\"vid\": \"0A0B0C0D0E01\"")]
    [InlineData("\"type\": \"text?\"", "\"type\": \"message?\"")]
    [InlineData("\"type\": \"list<text>\"", "\"type\": \"list<int32>\"")]
    [InlineData("\"type\": \"views<RowScope>\"", "\"type\": \"views<rowScope>\"")]
    [InlineData("\"type\": \"secret\"", "\"type\": \"password\"")]
    [InlineData("\"code\": 1", "\"code\": \"1\"")]
    public void WhatTheGeneratorRefusesInAScope_TheSchemaRefusesToo(string original, string mistake)
    {
        const string Board = """
            {
              "format": 1,
              "scope": "BoardScope",
              "vid": "0a0b0c0d0e01",
              "module": "home/board",
              "fields": [
                { "name": "nickname", "type": "text?" },
                { "name": "tags", "type": "list<text>" },
                { "name": "rows", "type": "views<RowScope>" }
              ],
              "actions": [ { "name": "onSignIn", "code": 1, "params": [ { "name": "p.password", "type": "secret" } ] } ]
            }
            """;
        AssertValid(s_scope, Board, "the board");

        var wrong = Board.Replace(original, mistake, StringComparison.Ordinal);
        Assert.NotEqual(Board, wrong);
        Assert.False(Evaluate(s_scope, wrong).IsValid, $"The schema accepts {mistake}.");
    }

    private static void AssertValid(JsonSchema schema, string json, string what)
    {
        var result = Evaluate(schema, json);
        var errors = (result.Details ?? []).Where(d => d.Errors is not null)
            .SelectMany(d => d.Errors!.Select(e => $"{d.InstanceLocation}: {e.Value}"));
        Assert.True(result.IsValid, $"{what} does not pass its schema: {string.Join("; ", errors)}");
    }

    private static EvaluationResults Evaluate(JsonSchema schema, string json)
    {
        using var document = JsonDocument.Parse(json);
        return schema.Evaluate(document.RootElement, new EvaluationOptions { OutputFormat = OutputFormat.List });
    }

    private static JsonSchema Schema(string name) =>
        JsonSchema.FromText(File.ReadAllText(Path.Combine(s_root, "src", "Wdc.Generators", "Schema", name)));

    private static string RepositoryRoot([CallerFilePath] string here = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", ".."));
}
