namespace Wdc.Generators;

/// <summary>
/// Generates <c>static EntityMapping&lt;T&gt; Mapping</c> for a partial repository: the table, a column per scalar field
/// (snake_case of the field's name), the declared relations, and the translation of the criteria.
/// </summary>
/// <remarks>
/// The repository implements <c>Sorting</c>, when its criteria has an ordering, and one <c>&lt;Name&gt;Condition</c> per
/// criterion that is not a column.
/// </remarks>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class SqlTableAttribute(Type entity, string table, string alias) : Attribute
{
    public Type Entity { get; } = entity;

    public string Table { get; } = table;

    /// <summary>The prefix of the table's aliases in the SQL.</summary>
    public string Alias { get; } = alias;

    /// <summary>The database assigns the key (identity).</summary>
    public bool GeneratedKey { get; set; }
}
