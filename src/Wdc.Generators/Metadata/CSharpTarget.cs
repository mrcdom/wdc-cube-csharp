namespace Wdc.Generators;

/// <summary>
/// What only the C# code needs to know, read from <c>targets/csharp.json</c>: where each kind of file goes and its
/// namespace, how the headers name the metadata, and the namespace of each enum written by hand.
/// </summary>
/// <param name="Source">How the headers of the generated files name the metadata folder.</param>
/// <param name="Domain">The entities, criteria, orderings and contracts: a folder and namespace per module under it.</param>
/// <param name="Persistence">The SQL repositories.</param>
/// <param name="Enums">The namespace of each enum a field uses, by the enum's name.</param>
internal sealed record CSharpTarget(string Source, CodePlace Domain, CodePlace Persistence, IReadOnlyDictionary<string, string> Enums)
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
            Place(target.Object("domain")),
            Place(target.Object("persistence")),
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
    }

    /// <summary>The namespace of the enum <paramref name="name"/>.</summary>
    public string NamespaceOfEnum(string name, JsonFields where, string property) =>
        Enums.TryGetValue(name, out var @namespace)
            ? @namespace
            : throw where.Error(property, $"uses the enum {name}: add it to \"enums\" in {File}, with its namespace.");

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
