namespace Wdc.Generators;

/// <summary>The column of a scalar field whose name does not follow the convention.</summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
public sealed class ColumnAttribute(string property, string column) : Attribute
{
    public string Property { get; } = property;

    public string Column { get; } = column;
}
