namespace Wdc.Generators;

/// <summary>
/// What only the C# code needs to know, read from <c>targets/csharp.json</c>: where each kind of file goes and its
/// namespace, how the headers name the metadata, and the namespace of each enum written by hand. A part is needed only
/// when the folder describes what it is for: the domain and persistence for entities, the scopes and wires for scopes.
/// </summary>
/// <param name="Source">How the headers of the generated files name the metadata folder.</param>
/// <param name="Domain">The entities, criteria, orderings and contracts: a folder and namespace per module under it.</param>
/// <param name="Persistence">The SQL repositories.</param>
/// <param name="ScopesNamespace">The namespace of the scopes and values (written by hand), a module under it.</param>
/// <param name="Wires">The wires of the scopes and values, and the name of the class that lists them.</param>
/// <param name="Enums">The namespace of each enum a field uses, by the enum's name.</param>
internal sealed record CSharpTarget(
    string Source,
    CodePlace? Domain,
    CodePlace? Persistence,
    string? ScopesNamespace,
    WirePlace? Wires,
    IReadOnlyDictionary<string, string> Enums)
{
    /// <summary>Where the file is, relative to the metadata folder.</summary>
    public const string File = "targets/csharp.json";

    /// <summary>Reads the target; its folders are relative to <paramref name="metadataDirectory"/>.</summary>
    public static CSharpTarget Read(string json, string metadataDirectory)
    {
        var target = JsonFields.Root(File, json);
        MetadataFormat.Check(target);
        var result = new CSharpTarget(
            target.Text("source"),
            target.OptionalObject("domain") is { } domain ? Place(domain) : null,
            target.OptionalObject("persistence") is { } persistence ? Place(persistence) : null,
            target.OptionalObject("scopes") is { } scopes ? ScopesNamespaceOf(scopes) : null,
            target.OptionalObject("wires") is { } wires ? Wires(wires) : null,
            EnumNamespaces(target.OptionalObject("enums")));
        target.Done("$schema");
        return result;

        CodePlace Place(JsonFields place)
        {
            var read = new CodePlace(
                Path.GetFullPath(Path.Combine(metadataDirectory, place.Text("directory"))),
                place.Text("namespace"));
            place.Done();
            return read;
        }

        WirePlace Wires(JsonFields wires)
        {
            var read = new WirePlace(
                new CodePlace(Path.GetFullPath(Path.Combine(metadataDirectory, wires.Text("directory"))), wires.Text("namespace")),
                wires.Text("catalog"));
            wires.Done();
            return read;
        }

        static string ScopesNamespaceOf(JsonFields scopes)
        {
            var @namespace = scopes.Text("namespace");
            scopes.Done();
            return @namespace;
        }
    }

    /// <summary>The domain's place; the entities need it.</summary>
    public CodePlace RequireDomain() => Domain ?? throw Missing("domain", "entities");

    /// <summary>The persistence's place; the entities need it.</summary>
    public CodePlace RequirePersistence() => Persistence ?? throw Missing("persistence", "entities");

    /// <summary>The namespace of the scopes; the scopes and values need it.</summary>
    public string RequireScopesNamespace() => ScopesNamespace ?? throw Missing("scopes", "scopes and values");

    /// <summary>The wires' place; the scopes and values need it.</summary>
    public WirePlace RequireWires() => Wires ?? throw Missing("wires", "scopes and values");

    /// <summary>The namespace of the enum <paramref name="name"/>.</summary>
    public string NamespaceOfEnum(string name, JsonFields where, string property) =>
        Enums.TryGetValue(name, out var @namespace)
            ? @namespace
            : throw where.Error(property, $"uses the enum {name}: add it to \"enums\" in {File}, with its namespace.");

    private static ModelException Missing(string part, string what) =>
        new($"{File}: {part} is missing: the folder describes {what}, and it says where their code goes.");

    private static Dictionary<string, string> EnumNamespaces(JsonFields? enums)
    {
        var namespaces = new Dictionary<string, string>(StringComparer.Ordinal);
        if (enums is null)
        {
            return namespaces;
        }

        foreach (var name in enums.Names())
        {
            namespaces[name] = enums.Text(name);
        }

        return namespaces;
    }
}

/// <summary>A folder of generated files and the namespace that goes with it.</summary>
internal sealed record CodePlace(string Directory, string Namespace);

/// <summary>The folder and namespace of the wires, and the class that lists them all (<c>StoreWires</c>).</summary>
internal sealed record WirePlace(CodePlace Place, string Catalog);
