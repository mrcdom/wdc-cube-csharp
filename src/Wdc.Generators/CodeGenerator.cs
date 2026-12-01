namespace Wdc.Generators;

/// <summary>
/// Writes the C# code an application describes in a metadata folder, where <c>targets/csharp.json</c> says: for each
/// file of <c>entities/</c>, the entity, its criteria, its orderings, its repository's contract and its SQL repository;
/// for each file of <c>scopes/</c> and <c>values/</c>, the wire that carries it to a remote client, and a catalog of the
/// scopes' wires.
/// </summary>
/// <remarks>
/// <para>
/// The metadata is JSON that does not depend on C#: the same folder can drive the generator of another language. The
/// generated files are ordinary C#, meant to be read and kept in the repository. Each type has an area between
/// <c>// &lt;custom-code&gt;</c> and <c>// &lt;/custom-code&gt;</c> for code written by hand, kept when the file is
/// generated again.
/// </para>
/// <para>A problem in the metadata throws <see cref="ModelException"/>, naming the file and the property.</para>
/// </remarks>
public static class CodeGenerator
{
    /// <summary>
    /// The files as they should be. <paramref name="read"/> gives the current content of a path, or
    /// <see langword="null"/> when there is none: its custom area is kept. Nothing is written.
    /// </summary>
    /// <param name="metadataDirectory">The metadata folder.</param>
    /// <param name="read">The content of a generated file now, by its path.</param>
    public static IReadOnlyList<GeneratedFile> Render(string metadataDirectory, Func<string, string?> read)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(metadataDirectory);
        ArgumentNullException.ThrowIfNull(read);
        return Render(MetadataFolder.Load(metadataDirectory), read);
    }

    /// <summary>
    /// Renders over the files on disk and writes those that changed, whose paths it returns. Everything is rendered
    /// before anything is written: a problem leaves the files as they were.
    /// </summary>
    /// <param name="metadataDirectory">The metadata folder.</param>
    public static IReadOnlyList<string> Write(string metadataDirectory) =>
        CodeFiles.Write(Render(metadataDirectory, path => File.Exists(path) ? File.ReadAllText(path) : null));

    internal static IReadOnlyList<GeneratedFile> Render(MetadataFolder metadata, Func<string, string?> read)
    {
        var target = metadata.Target();
        var files = new List<GeneratedFile>();

        var entityFiles = metadata.FilesOf(MetadataFolder.Entities);
        if (entityFiles.Count > 0)
        {
            var reader = new EntityReader(target);
            var entities = new DomainModel([.. entityFiles.Select(file => reader.Read(file.Key, file.Value))]);
            entities.Validate();
            files.AddRange(new EntityFiles(entities, target).Render(read));
        }

        var scopeFiles = metadata.FilesOf(MetadataFolder.Scopes);
        var valueFiles = metadata.FilesOf(MetadataFolder.Values);
        if (scopeFiles.Count + valueFiles.Count > 0)
        {
            var reader = new ScopeMetadataReader(target);
            var scopes = new ScopeModel(
                [.. scopeFiles.Select(file => reader.ReadScope(file.Key, file.Value))],
                [.. valueFiles.Select(file => reader.ReadValue(file.Key, file.Value))]);
            scopes.Validate();
            files.AddRange(new WireFiles(scopes, target).Render(read));
        }

        return files;
    }
}
