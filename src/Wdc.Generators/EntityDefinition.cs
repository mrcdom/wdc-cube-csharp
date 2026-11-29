namespace Wdc.Generators;

/// <summary>
/// One entity, described: its table, fields, relations, filters and orderings. Each call adds to the description, in
/// the order the code is written in.
/// </summary>
public sealed class EntityDefinition
{
    internal EntityDefinition(string name, string group, string table, string alias)
    {
        Name = name;
        Group = group;
        Table = table;
        Alias = alias;
    }

    internal string Name { get; }

    internal string Group { get; }

    internal string Table { get; }

    internal string Alias { get; }

    internal KeyMember? KeyField { get; private set; }

    internal List<Member> Members { get; } = [];

    internal List<FilterMember> Filters { get; } = [];

    internal List<OrderingMember> Orderings { get; } = [];

    internal Dictionary<GeneratedType, string> Docs { get; } = [];

    internal Dictionary<GeneratedType, SortedSet<string>> Usings { get; } = [];

    internal string? MappingDoc { get; private set; }

    /// <summary>The documentation of a generated type. It may use XML documentation tags.</summary>
    public EntityDefinition Summary(GeneratedType type, string text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        Docs[type] = text;
        return this;
    }

    /// <summary>The documentation of the repository's <c>Mapping</c>.</summary>
    public EntityDefinition MappingSummary(string text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        MappingDoc = text;
        return this;
    }

    /// <summary>A namespace the custom code of a generated type needs.</summary>
    public EntityDefinition Using(GeneratedType type, string @namespace)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(@namespace);
        if (!Usings.TryGetValue(type, out var set))
        {
            Usings[type] = set = new SortedSet<string>(StringComparer.Ordinal);
        }

        set.Add(@namespace);
        return this;
    }

    /// <summary>The primary key. <paramref name="generated"/>: the database assigns it.</summary>
    public EntityDefinition Key(string name, FieldType type, bool generated = false, string? column = null, string? doc = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(type);
        if (KeyField is not null)
        {
            throw new ModelException($"{Name} has two keys.");
        }

        KeyField = new KeyMember(name, type, column ?? Naming.Snake(name), generated, doc);
        Members.Add(KeyField);
        return this;
    }

    /// <summary>A value stored in a column, in snake case unless <paramref name="column"/> says otherwise.</summary>
    public EntityDefinition Field(string name, FieldType type, string? column = null, bool inDefaultProjection = true,
        string? doc = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(type);
        Members.Add(new ScalarMember(name, type, column ?? Naming.Snake(name), inDefaultProjection, doc));
        return this;
    }

    /// <summary>Another entity, whose key is in <paramref name="column"/> of this table.</summary>
    public EntityDefinition Reference(string name, string to, string column, string? doc = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(to);
        ArgumentException.ThrowIfNullOrWhiteSpace(column);
        Members.Add(new ReferenceMember(name, to, column, doc));
        return this;
    }

    /// <summary>The entities whose <paramref name="column"/> holds the key of this one.</summary>
    public EntityDefinition Collection(string name, string of, string column, bool cascadeDelete = false, string? doc = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(of);
        ArgumentException.ThrowIfNullOrWhiteSpace(column);
        Members.Add(new CollectionMember(name, of, column, cascadeDelete, doc));
        return this;
    }

    /// <summary>
    /// A criterion over a column: of the field <paramref name="on"/> (the key, a value or a reference), or of the field
    /// with the criterion's own name.
    /// </summary>
    public EntityDefinition Filter(string name, Match match, string? on = null, string? doc = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Filters.Add(new FilterMember(name, match, on ?? name, null, doc));
        return this;
    }

    /// <summary>
    /// A criterion that is not a column. Its condition is written by hand, in the repository's custom area, as
    /// <c>&lt;Name&gt;Condition</c>.
    /// </summary>
    public EntityDefinition CustomFilter(string name, Match match, FieldType type, string? doc = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(type);
        Filters.Add(new FilterMember(name, match, null, type, doc));
        return this;
    }

    /// <summary>A named ordering. The first one declared is the default.</summary>
    public EntityDefinition Ordering(string name, params SortColumn[] columns)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(columns);
        if (columns.Length == 0)
        {
            throw new ModelException($"The ordering {name} of {Name} sorts by nothing.");
        }

        Orderings.Add(new OrderingMember(name, [.. columns]));
        return this;
    }
}
