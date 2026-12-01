namespace Wdc.Generators;

/// <summary>
/// The entities of an application, read from their metadata files, and what holds between them: every reference and
/// collection points at a described entity, and every filter and ordering at a field. Problems are reported in the
/// terms of the metadata (its file, its camel-case names).
/// </summary>
internal sealed class DomainModel(IReadOnlyList<EntityDefinition> entities)
{
    public IReadOnlyList<EntityDefinition> Entities { get; } = entities;

    public EntityDefinition Find(string name) =>
        Entities.FirstOrDefault(e => e.Name == name) ?? throw new ModelException($"No entity named {name} is described.");

    /// <summary>Refuses a description the generated code could not compile or run with.</summary>
    public void Validate()
    {
        var repeated = Entities.GroupBy(e => e.Name, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1);
        if (repeated is not null)
        {
            throw new ModelException($"{repeated.Key} is described twice.");
        }

        foreach (var entity in Entities)
        {
            Validate(entity);
        }
    }

    /// <summary>The column of a field, a key or a reference.</summary>
    public static string ColumnOf(EntityDefinition entity, string field) => entity.Members.FirstOrDefault(m => m.Name == field) switch
    {
        ScalarMember scalar => scalar.Column,
        ReferenceMember reference => reference.Column,
        CollectionMember => throw Problem(entity, $"{Naming.Camel(field)} is a collection: it has no column."),
        _ => throw Problem(entity, $"there is no field named {Naming.Camel(field)}."),
    };

    /// <summary>The value a filter over a field compares: for a reference, the target's key.</summary>
    public FieldType TypeOf(EntityDefinition entity, string field)
    {
        ColumnOf(entity, field);
        return entity.Members.First(m => m.Name == field) switch
        {
            ScalarMember scalar => scalar.Type,
            ReferenceMember reference => Find(reference.Target).KeyField!.Type,
            _ => throw Problem(entity, $"{Naming.Camel(field)} has no value to filter."),
        };
    }

    private void Validate(EntityDefinition entity)
    {
        if (entity.Orderings.Count == 0)
        {
            throw Problem(entity, "there is no ordering: declare at least the default one, first.");
        }

        Unique(entity, "field", entity.Members.Select(m => Naming.Camel(m.Name)));
        Unique(entity, "filter", entity.Filters.Select(f => Naming.Camel(f.Name)));
        Unique(entity, "ordering", entity.Orderings.Select(o => Naming.Wire(o.Name)));

        foreach (var member in entity.Members)
        {
            var target = member switch
            {
                ReferenceMember reference => reference.Target,
                CollectionMember collection => collection.Target,
                _ => null,
            };
            if (target is not null && Entities.All(e => e.Name != target))
            {
                throw Problem(entity, $"{Naming.Camel(member.Name)} points at {target}, and no entity named {target} is described.");
            }
        }

        foreach (var filter in entity.Filters)
        {
            var type = filter.CustomType ?? TypeOf(entity, filter.On!);
            if (filter.Match == Match.Text && type != FieldType.Text)
            {
                throw Problem(entity, $"the filter {Naming.Camel(filter.Name)} matches text, but its value is not text.");
            }
        }

        foreach (var column in entity.Orderings.SelectMany(o => o.Columns))
        {
            ColumnOf(entity, column.Field);
        }
    }

    private static void Unique(EntityDefinition entity, string kind, IEnumerable<string> names)
    {
        if (names.GroupBy(n => n, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1) is { } repeated)
        {
            throw Problem(entity, $"there are two {kind}s named {repeated.Key}.");
        }
    }

    private static ModelException Problem(EntityDefinition entity, string problem) => new($"{entity.Source}: {problem}");
}
