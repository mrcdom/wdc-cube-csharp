namespace Wdc.Generators;

/// <summary>
/// The five files of each entity, and what they share: where the domain files of a module go, their namespace, and
/// the start of a file (header, imports, namespace and the type's summary).
/// </summary>
internal sealed class EntityFiles(DomainModel model, CSharpTarget target)
{
    private readonly CodePlace _domain = target.RequireDomain();

    public DomainModel Model => model;

    /// <summary>The folder and namespace of the SQL repositories.</summary>
    public CodePlace Persistence { get; } = target.RequirePersistence();

    /// <summary>Every file of every entity, with what its custom area holds now (<paramref name="read"/> gives it).</summary>
    public IReadOnlyList<GeneratedFile> Render(Func<string, string?> read)
    {
        var files = new List<GeneratedFile>();
        foreach (var entity in model.Entities)
        {
            var domain = DomainDirectoryOf(entity);
            Add(Path.Combine(domain, $"{entity.Name}.cs"), kept => new EntityWriter(this).Write(entity, kept));
            Add(Path.Combine(domain, $"{entity.Name}Criteria.cs"), kept => new CriteriaWriter(this).Write(entity, kept));
            var orderBy = Path.Combine(domain, $"{entity.Name}OrderBy.cs");
            files.Add(new GeneratedFile(orderBy, new OrderByWriter(this).Write(entity))); // an enum: nothing to add by hand
            Add(Path.Combine(domain, $"I{entity.Name}Repository.cs"), kept => new ContractWriter(this).Write(entity, kept));
            Add(Path.Combine(Persistence.Directory, $"{entity.Name}Repository.cs"),
                kept => new RepositoryWriter(this).Write(entity, kept));
        }

        return files;

        void Add(string path, Func<IReadOnlyList<string>, string> write) =>
            files.Add(new GeneratedFile(path, write(CodeFiles.Kept(path, read))));
    }

    /// <summary>The namespace of the entity's domain files: the module's, under the domain namespace.</summary>
    public string DomainNamespaceOf(EntityDefinition entity) => string.Join('.', [_domain.Namespace, .. entity.Module]);

    /// <summary>
    /// A file of the entity up to its type: the header, the imports (the generated type's own, then those its custom
    /// code asked for), the namespace and the summary of the type.
    /// </summary>
    public CodeText Start(EntityDefinition entity, GeneratedType type, string @namespace, IEnumerable<string> usings)
    {
        var asked = entity.Usings.GetValueOrDefault(type) ?? [];
        var code = CodeFiles.Start(CodeFiles.Header(entity.Source), usings.Concat(asked), @namespace);
        return code.Doc(entity.Docs.GetValueOrDefault(type));
    }

    private string DomainDirectoryOf(EntityDefinition entity) => Path.Combine([_domain.Directory, .. entity.Module]);
}
