using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Wdc.Generators.Analyzer;

namespace Wdc.Generators.Tests;

/// <summary>Runs the generators on source given as text, and compiles the result.</summary>
internal static class Driven
{
    private const string Usings = """
        using System;
        using System.Collections.Generic;
        using Wdc.Domain;
        using Wdc.Generators;
        using Wdc.Persistence;

        """;

    private static readonly CSharpParseOptions s_parse = new(LanguageVersion.CSharp14);

    // The libraries this test runs with, which are the ones the source is compiled against.
    private static readonly ImmutableArray<MetadataReference> s_references =
    [
        .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
            .Where(path => !Path.GetFileName(path).StartsWith("Wdc.Generators.Tests", StringComparison.Ordinal))
            .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path)),
    ];

    public static (List<string> Diagnostics, string Generated, CSharpCompilation Compilation) Run(string source,
        params MetadataReference[] extra)
    {
        var compilation = CSharpCompilation.Create("Driven" + Guid.NewGuid().ToString("N"),
            [CSharpSyntaxTree.ParseText(Usings + source, s_parse)], [.. s_references, .. extra],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        var driver = CSharpGeneratorDriver.Create(
                [new EntityModelGenerator().AsSourceGenerator(), new CriteriaGenerator().AsSourceGenerator(),
                    new SqlMappingGenerator().AsSourceGenerator()], parseOptions: s_parse)
            .RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics);
        var generated = string.Join("\n", driver.GetRunResult().GeneratedTrees.Select(t => t.ToString()));
        return ([.. diagnostics.Select(d => d.Id).Order(StringComparer.Ordinal)], generated, (CSharpCompilation)output);
    }

    /// <summary>The errors of the compilation, which a correct generation has none of.</summary>
    public static List<string> Errors(CSharpCompilation compilation) =>
        [.. compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).Select(d => d.ToString())];

    public static MetadataReference Image(CSharpCompilation compilation)
    {
        var stream = new MemoryStream();
        var result = compilation.Emit(stream);
        Assert.True(result.Success, string.Join("\n", result.Diagnostics));
        return MetadataReference.CreateFromImage(stream.ToArray());
    }
}
