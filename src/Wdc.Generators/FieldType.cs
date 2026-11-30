namespace Wdc.Generators;

/// <summary>The type of a field: what the property is declared as and the value kind that reads and writes it.</summary>
public sealed class FieldType
{
    private FieldType(string typeName, string valueKind, string? @namespace = null)
    {
        TypeName = typeName;
        ValueKind = valueKind;
        Namespace = @namespace;
    }

    public static FieldType Int32 { get; } = new("int", "ValueKinds.Int32");

    public static FieldType Int64 { get; } = new("long", "ValueKinds.Int64");

    public static FieldType Double { get; } = new("double", "ValueKinds.Double");

    public static FieldType Decimal { get; } = new("decimal", "ValueKinds.Decimal");

    public static FieldType Text { get; } = new("string", "ValueKinds.String");

    public static FieldType Boolean { get; } = new("bool", "ValueKinds.Boolean");

    public static FieldType Instant { get; } = new("DateTimeOffset", "ValueKinds.Instant");

    public static FieldType Date { get; } = new("DateOnly", "ValueKinds.Date");

    public static FieldType Uuid { get; } = new("Guid", "ValueKinds.Uuid");

    public static FieldType Bytes { get; } = new("byte[]", "ValueKinds.Bytes");

    /// <summary>The C# type, without the <c>?</c>.</summary>
    internal string TypeName { get; }

    internal string ValueKind { get; }

    /// <summary>The namespace the type needs imported, if any.</summary>
    internal string? Namespace { get; }

    /// <summary>An enum written by hand, stored and sent by name.</summary>
    public static FieldType Enum(string name, string @namespace)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(@namespace);
        return new FieldType(name, $"ValueKinds.Enum<{name}>()", @namespace);
    }
}
