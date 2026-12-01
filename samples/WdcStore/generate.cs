#:project WdcStore.Generators/WdcStore.Generators.csproj
#:property TargetFrameworks=net11.0
#:property PublishAot=false

// Writes what the WdcStore sample generates from its sources: the design tokens (Design/tokens.json) for the web views,
// Avalonia and MAUI; the keys, typed messages and languages of the catalogs (WdcStore.I18n/Catalog); the entities,
// criteria and repositories described in WdcStore.Generators/Metadata; and the wires of the scopes described in
// WdcStore.Generators/StoreScopes.cs. Run it after editing a source, from this folder:
//     dotnet build generate.cs && dotnet run --no-build generate.cs
// The tests fail while a generated file is out of date.
using Wdc.Generators;
using WdcStore.Generators;

var here = Path.GetDirectoryName(Path.GetFullPath(args.Length > 0 ? args[0] : "generate.cs"))!;
foreach (var path in CodeGenerator.Write(Path.Combine(here, "WdcStore.Generators", "Metadata"))
    .Concat(StoreScopes.Describe().Write(StoreScopes.Layout(here))))
{
    Console.WriteLine($"wrote     {path}");
}

var tokens = File.ReadAllText(Path.Combine(here, "Design", "tokens.json"));
Write(Path.Combine(here, "WdcStore.Blazor.Views", "wwwroot", "tokens.css"), DesignTokens.Css(tokens));
Write(Path.Combine(here, "WdcStore.Avalonia", "Tokens.axaml"), DesignTokens.Axaml(tokens));
Write(Path.Combine(here, "WdcStore.Maui", "StoreTokens.cs"), DesignTokens.CSharp(tokens, "WdcStore.Maui"));

var i18n = Path.Combine(here, "WdcStore.I18n");
var catalogs = Directory.GetFiles(Path.Combine(i18n, "Catalog"), "messages.*.json")
    .ToDictionary(f => Path.GetFileName(f)["messages.".Length..^".json".Length], f => MessageCatalog.Read(File.ReadAllText(f)));
if (MessageCatalog.Check(catalogs) is { Count: > 0 } problems)
{
    Console.Error.WriteLine(string.Join(Environment.NewLine, problems));
    return 1;
}

var reference = catalogs[MessageCatalog.DefaultLanguage];
Write(Path.Combine(i18n, "MessageKeys.cs"), MessageCatalog.Keys(reference));
Write(Path.Combine(i18n, "Texts.cs"), MessageCatalog.Factories(reference));
Write(Path.Combine(i18n, "Languages.cs"), MessageCatalog.Languages(catalogs.Keys));
return 0;

static void Write(string path, string content)
{
    var changed = !File.Exists(path) || File.ReadAllText(path) != content;
    if (changed)
    {
        File.WriteAllText(path, content);
    }

    Console.WriteLine($"{(changed ? "wrote    " : "unchanged")} {path}");
}
