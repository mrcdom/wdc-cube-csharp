namespace Wdc.Generators;

/// <summary>
/// One entity, as its metadata file describes it: its table, fields, relations, filters and orderings. Names are in
/// their C# form, and documentation texts are already C# documentation.
/// </summary>
internal sealed class EntityDefinition
{
    public EntityDefinition(string name, IReadOnlyList<string> module, string table, string alias, string source)
    {
        Name = name;
        Module = module;
        Table = table;
        Alias = alias;
        Source = source;
    }

    public string Name { get; }

    /// <summary>The module, one Pascal-case name per level (<c>["Home", "Products"]</c>).</summary>
    public IReadOnlyList<string> Module { get; }

    public string Table { get; }

    public string Alias { get; }

    /// <summary>The metadata file, as the headers of the generated files name it.</summary>
    public string Source { get; }

    public KeyMember? KeyField { get; private set; }

    /// <summary>The key, the fields, the references and the collections, in that order.</summary>
    public List<Member> Members { get; } = [];

    public List<FilterMember> Filters { get; } = [];

    public List<OrderingMember> Orderings { get; } = [];

    /// <summary>The documentation of each generated type.</summary>
    public Dictionary<GeneratedType, string> Docs { get; } = [];

    /// <summary>The namespaces the custom code of each generated type needs.</summary>
    public Dictionary<GeneratedType, SortedSet<string>> Usings { get; } = [];

    /// <summary>The documentation of the repository's <c>Mapping</c>.</summary>
    public string? MappingDoc { get; set; }

    public void AddUsing(GeneratedType type, string @namespace)
    {
        if (!Usings.TryGetValue(type, out var set))
        {
            Usings[type] = set = new SortedSet<string>(StringComparer.Ordinal);
        }

        set.Add(@namespace);
    }

    public void SetKey(KeyMember key)
    {
        KeyField = key;
        Members.Add(key);
    }
}
