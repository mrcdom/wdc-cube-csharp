namespace Wdc.Generators;

/// <summary>
/// The entities of an application, described in code, and the writer of their files. For each one: the entity, its
/// criteria and orderings, the repository's contract and the SQL repository.
/// </summary>
/// <remarks>
/// The files are ordinary C#, meant to be read and kept in the repository. Each type has an area between
/// <c>// &lt;custom-code&gt;</c> and <c>// &lt;/custom-code&gt;</c> for code written by hand, kept when the file is
/// generated again.
/// </remarks>
public sealed class DomainModel
{
    private const string HeaderStart = "// Generated from ";

    private readonly List<EntityDefinition> _entities = [];

    /// <summary>
    /// Adds an entity of the domain folder <paramref name="group"/>, stored in <paramref name="table"/>, whose rows are
    /// aliased with <paramref name="alias"/> in queries.
    /// </summary>
    public EntityDefinition Entity(string name, string group, string table, string alias)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(group);
        ArgumentException.ThrowIfNullOrWhiteSpace(table);
        ArgumentException.ThrowIfNullOrWhiteSpace(alias);
        if (_entities.Any(e => e.Name == name))
        {
            throw new ModelException($"{name} is described twice.");
        }

        var entity = new EntityDefinition(name, group, table, alias);
        _entities.Add(entity);
        return entity;
    }

    /// <summary>
    /// The files as they should be. <paramref name="read"/> returns the current content of a path, or
    /// <see langword="null"/>: its custom area is kept. Nothing is written.
    /// </summary>
    public IReadOnlyList<GeneratedFile> Render(CodeLayout layout, Func<string, string?> read)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(read);
        Validate();

        var header = $"{HeaderStart}{layout.Source}: change the description there.\n// In this file, only the custom area is kept.";
        var writer = new TypeWriter(this, layout, header);
        var files = new List<GeneratedFile>();
        foreach (var entity in _entities)
        {
            var domain = Path.Combine(layout.DomainDirectory, entity.Group);
            Add(Path.Combine(domain, $"{entity.Name}.cs"), kept => writer.Entity(entity, kept));
            Add(Path.Combine(domain, $"{entity.Name}Criteria.cs"), kept => writer.Criteria(entity, kept));
            var orderBy = Path.Combine(domain, $"{entity.Name}OrderBy.cs");
            files.Add(new GeneratedFile(orderBy, writer.OrderBy(entity))); // an enum: nothing to add by hand
            Add(Path.Combine(domain, $"I{entity.Name}Repository.cs"), kept => writer.Contract(entity, kept));
            Add(Path.Combine(layout.PersistenceDirectory, $"{entity.Name}Repository.cs"), kept => writer.Repository(entity, kept));
        }

        return files;

        void Add(string path, Func<IReadOnlyList<string>, string> render) =>
            files.Add(new GeneratedFile(path, render(CustomAreas.Read(path, read(path), HeaderStart))));
    }

    /// <summary>Renders over the files on disk and writes those that changed, whose paths it returns.</summary>
    public IReadOnlyList<string> Write(CodeLayout layout)
    {
        // Everything is rendered before anything is written: a problem leaves the files as they were.
        var files = Render(layout, path => File.Exists(path) ? File.ReadAllText(path) : null);
        var written = new List<string>();
        foreach (var file in files)
        {
            if (File.Exists(file.Path) && File.ReadAllText(file.Path).Replace("\r\n", "\n", StringComparison.Ordinal) == file.Content)
            {
                continue;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file.Path))!);
            File.WriteAllText(file.Path, file.Content);
            written.Add(file.Path);
        }

        return written;
    }

    internal EntityDefinition Find(string name) =>
        _entities.FirstOrDefault(e => e.Name == name) ?? throw new ModelException($"No entity named {name} is described.");

    private void Validate()
    {
        foreach (var entity in _entities)
        {
            if (entity.KeyField is null)
            {
                throw new ModelException($"{entity.Name} has no key.");
            }

            if (entity.Orderings.Count == 0)
            {
                throw new ModelException($"{entity.Name} has no ordering: declare at least the default one.");
            }

            Unique(entity, "field", entity.Members.Select(m => m.Name));
            Unique(entity, "filter", entity.Filters.Select(f => f.Name));
            Unique(entity, "ordering", entity.Orderings.Select(o => o.Name));

            foreach (var member in entity.Members)
            {
                if (member is ReferenceMember reference && Find(reference.Target).KeyField is null)
                {
                    throw new ModelException($"{reference.Target}, referenced by {entity.Name}, has no key.");
                }

                if (member is CollectionMember collection)
                {
                    Find(collection.Target);
                }
            }

            foreach (var filter in entity.Filters)
            {
                var type = filter.CustomType ?? TypeOf(entity, filter.On!);
                if (filter.Match == Match.Text && type != FieldType.Text)
                {
                    throw new ModelException($"The filter {filter.Name} of {entity.Name} matches text, but its value is not text.");
                }
            }

            foreach (var column in entity.Orderings.SelectMany(o => o.Columns))
            {
                ColumnOf(entity, column.Field);
            }
        }
    }

    /// <summary>The column of a field, a key or a reference.</summary>
    internal static string ColumnOf(EntityDefinition entity, string field) => entity.Members.FirstOrDefault(m => m.Name == field) switch
    {
        ScalarMember scalar => scalar.Column,
        ReferenceMember reference => reference.Column,
        CollectionMember => throw new ModelException($"{field} of {entity.Name} is a collection: it has no column."),
        _ => throw new ModelException($"{entity.Name} has no field named {field}."),
    };

    /// <summary>The value a filter over a field compares: for a reference, the target's key.</summary>
    internal FieldType TypeOf(EntityDefinition entity, string field)
    {
        ColumnOf(entity, field);
        return entity.Members.First(m => m.Name == field) switch
        {
            ScalarMember scalar => scalar.Type,
            ReferenceMember reference => Find(reference.Target).KeyField!.Type,
            _ => throw new ModelException($"{field} of {entity.Name} has no value to filter."),
        };
    }

    private static void Unique(EntityDefinition entity, string kind, IEnumerable<string> names)
    {
        if (names.GroupBy(n => n, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1) is { } repeated)
        {
            throw new ModelException($"{entity.Name} has two {kind}s named {repeated.Key}.");
        }
    }
}
