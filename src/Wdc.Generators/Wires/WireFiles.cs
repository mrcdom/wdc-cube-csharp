namespace Wdc.Generators;

/// <summary>
/// The wires of the scopes and values, and the catalog of them all, and what they share: the namespace of a module
/// of scopes, and the start of a file.
/// </summary>
internal sealed class WireFiles(ScopeModel model, CSharpTarget target)
{
    private readonly string _scopesNamespace = target.RequireScopesNamespace();

    public ScopeModel Model => model;

    /// <summary>The folder, namespace and catalog class of the wires.</summary>
    public WirePlace Wires { get; } = target.RequireWires();

    /// <summary>How the headers name the scopes' folder of the metadata, for the catalog.</summary>
    public string ScopesSource => $"{target.Source}/{MetadataFolder.Scopes}";

    /// <summary>Every wire, then the catalog, with what its custom area holds now (<paramref name="read"/> gives it).</summary>
    public IReadOnlyList<GeneratedFile> Render(Func<string, string?> read)
    {
        var files = new List<GeneratedFile>();
        foreach (var value in model.Values)
        {
            Add($"{value.Name}Wire.cs", kept => new ValueWireWriter(this).Write(value, kept));
        }

        foreach (var scope in model.Scopes)
        {
            Add($"{scope.Name}Wire.cs", kept => new ScopeWireWriter(this).Write(scope, kept));
        }

        Add($"{Wires.Catalog}.cs", kept => new CatalogWriter(this).Write(kept));
        return files;

        void Add(string file, Func<IReadOnlyList<string>, string> write)
        {
            var path = Path.Combine(Wires.Place.Directory, file);
            files.Add(new GeneratedFile(path, write(CodeFiles.Kept(path, read))));
        }
    }

    /// <summary>The namespace of the scopes and values of <paramref name="module"/>.</summary>
    public string NamespaceOf(IReadOnlyList<string> module) => string.Join('.', [_scopesNamespace, .. module]);

    /// <summary>A wire's file up to its type: the header, the imports, the wires' namespace and the type's summary.</summary>
    public CodeText Start(string source, IEnumerable<string> usings, string summary) =>
        CodeFiles.Start(CodeFiles.Header(source), usings, Wires.Place.Namespace).Doc(summary);
}
