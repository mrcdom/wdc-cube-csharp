namespace Wdc.Generators;

/// <summary>How a reference is stored: the column of this table that holds the referenced entity's key.</summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
public sealed class ReferenceAttribute(string property, string column) : Attribute
{
    public string Property { get; } = property;

    public string Column { get; } = column;

    /// <summary>The referenced entity's repository, when more than one maps it or it is written by hand.</summary>
    public Type? Repository { get; set; }
}
