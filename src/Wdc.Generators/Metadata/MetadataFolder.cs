namespace Wdc.Generators;

/// <summary>
/// The files of a metadata folder, by their path inside it (<c>entities/Purchase.json</c>, with <c>/</c> on every
/// system): one file per entity under <c>entities/</c>, and the C# target in <c>targets/csharp.json</c>.
/// </summary>
/// <param name="Directory">The folder, which the target's folders are relative to.</param>
/// <param name="Files">The text of each file, by its path inside the folder.</param>
internal sealed record MetadataFolder(string Directory, IReadOnlyDictionary<string, string> Files)
{
    /// <summary>The folder of the entities.</summary>
    public const string Entities = "entities";

    /// <summary>Reads the JSON files of the folder from disk.</summary>
    public static MetadataFolder Load(string directory)
    {
        var files = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var path in System.IO.Directory.GetFiles(directory, "*.json", SearchOption.AllDirectories))
        {
            files[Path.GetRelativePath(directory, path).Replace('\\', '/')] = File.ReadAllText(path);
        }

        return new MetadataFolder(directory, files);
    }

    /// <summary>The entity files, in the order of their paths.</summary>
    public IEnumerable<KeyValuePair<string, string>> EntityFiles() =>
        Files.Where(f => f.Key.StartsWith(Entities + "/", StringComparison.Ordinal)).OrderBy(f => f.Key, StringComparer.Ordinal);

    /// <summary>The C# target.</summary>
    public CSharpTarget Target() =>
        Files.TryGetValue(CSharpTarget.File, out var json)
            ? CSharpTarget.Read(json, Directory)
            : throw new ModelException($"{Path.Combine(Directory, CSharpTarget.File)} is missing: it says where the C# files go.");
}
