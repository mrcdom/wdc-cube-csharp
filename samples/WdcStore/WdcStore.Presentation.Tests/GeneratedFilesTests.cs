using Wdc.Generators;
using WdcStore.Generators;

namespace WdcStore.Presentation.Tests;

/// <summary>
/// What samples/WdcStore/generate.cs writes is in step with its sources: run the script after editing one (the message
/// says which file is behind).
/// </summary>
public sealed class GeneratedFilesTests
{
    private static readonly string s_wdcStore = Path.Combine(RepositoryRoot(), "samples", "WdcStore");

    /// <summary>The folder of the WdcStore sample in the repository.</summary>
    internal static string WdcStore => s_wdcStore;

    [Fact]
    public void TheDesignTokens_AreGenerated()
    {
        var tokens = File.ReadAllText(Path.Combine(s_wdcStore, "Design", "tokens.json"));

        AssertInStep(Path.Combine("WdcStore.Blazor.Views", "wwwroot", "tokens.css"), DesignTokens.Css(tokens));
        AssertInStep(Path.Combine("WdcStore.Avalonia", "Tokens.axaml"), DesignTokens.Axaml(tokens));
        AssertInStep(Path.Combine("WdcStore.Maui", "StoreTokens.cs"), DesignTokens.CSharp(tokens, "WdcStore.Maui"));
    }

    [Fact]
    public void TheMessageKeysFactoriesAndLanguages_AreGenerated()
    {
        var catalogs = Catalogs();
        var reference = catalogs[MessageCatalog.DefaultLanguage];

        AssertInStep(Path.Combine("WdcStore.I18n", "MessageKeys.cs"), MessageCatalog.Keys(reference));
        AssertInStep(Path.Combine("WdcStore.I18n", "Texts.cs"), MessageCatalog.Factories(reference));
        AssertInStep(Path.Combine("WdcStore.I18n", "Languages.cs"), MessageCatalog.Languages(catalogs.Keys));
    }

    [Fact]
    public void TheEntitiesRepositoriesAndWires_AreGenerated()
    {
        // Over what is on disk, so the custom areas are the same: any other difference means the model moved on, or a
        // file was changed by hand outside its custom area (generating would drop that change).
        var metadata = Path.Combine(s_wdcStore, "WdcStore.Generators", "Metadata");
        var files = CodeGenerator.Render(metadata, path => File.Exists(path) ? File.ReadAllText(path) : null)
            .Concat(StoreScopes.Describe().Render(StoreScopes.Layout(s_wdcStore), File.ReadAllText)).ToList();

        Assert.NotEmpty(files);
        foreach (var file in files)
        {
            AssertInStep(Path.GetRelativePath(s_wdcStore, file.Path), file.Content);
        }
    }

    /// <summary>Every catalog of WdcStore.I18n, by language tag.</summary>
    internal static Dictionary<string, IReadOnlyDictionary<string, string>> Catalogs() =>
        Directory.GetFiles(Path.Combine(s_wdcStore, "WdcStore.I18n", "Catalog"), "messages.*.json").ToDictionary(
            f => Path.GetFileName(f)["messages.".Length..^".json".Length],
            f => MessageCatalog.Read(File.ReadAllText(f)));

    [Fact]
    public void AColorWithAlpha_IsWrittenInTheOrderOfEachRenderer()
    {
        const string Tokens = """{"color": {"$type": "color", "toast": {"$value": "#333333E6"}}}""";

        Assert.Contains("--toast: #333333E6;", DesignTokens.Css(Tokens), StringComparison.Ordinal);
        Assert.Contains("<Color x:Key=\"ToastColor\">#E6333333</Color>", DesignTokens.Axaml(Tokens), StringComparison.Ordinal);
    }

    private static void AssertInStep(string relativePath, string expected)
    {
        var actual = File.ReadAllText(Path.Combine(s_wdcStore, relativePath)).ReplaceLineEndings("\n");
        Assert.True(actual == expected, $"{relativePath} is out of date: run samples/WdcStore/generate.cs.");
    }

    private static string RepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "wdc-cube.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException("The repository root (wdc-cube.slnx) was not found above the test's folder.");
    }
}
