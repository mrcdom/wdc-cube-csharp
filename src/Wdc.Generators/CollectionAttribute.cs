namespace Wdc.Generators;

/// <summary>How a collection is stored: the column of the children's table that holds this entity's key.</summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
public sealed class CollectionAttribute(string property, string column) : Attribute
{
    public string Property { get; } = property;

    public string Column { get; } = column;

    /// <summary>The children belong to this entity: deleting it deletes them.</summary>
    public bool CascadeDelete { get; set; }

    /// <summary>The children's repository, when more than one maps them or it is written by hand.</summary>
    public Type? Repository { get; set; }
}
