namespace Wdc.Generators;

/// <summary>The type of a field: what the property is declared as and the value kind that reads and writes it.</summary>
internal sealed class FieldType
{
    private FieldType(string typeName, string valueKind, string? @namespace = null)
    {
        TypeName = typeName;
        ValueKind = valueKind;
        Namespace = @namespace;
    }

    /// <summary>A property of type <c>int?</c>, read and written by <c>ValueKinds.Int32</c>.</summary>
    public static FieldType Int32 { get; } = new("int", "ValueKinds.Int32");

    /// <summary>A property of type <c>long?</c>, read and written by <c>ValueKinds.Int64</c>.</summary>
    public static FieldType Int64 { get; } = new("long", "ValueKinds.Int64");

    /// <summary>A property of type <c>double?</c>, read and written by <c>ValueKinds.Double</c>.</summary>
    public static FieldType Double { get; } = new("double", "ValueKinds.Double");

    /// <summary>A property of type <c>decimal?</c>, read and written by <c>ValueKinds.Decimal</c>.</summary>
    public static FieldType Decimal { get; } = new("decimal", "ValueKinds.Decimal");

    /// <summary>A property of type <c>string?</c>, read and written by <c>ValueKinds.String</c>.</summary>
    public static FieldType Text { get; } = new("string", "ValueKinds.String");

    /// <summary>A property of type <c>bool?</c>, read and written by <c>ValueKinds.Boolean</c>.</summary>
    public static FieldType Boolean { get; } = new("bool", "ValueKinds.Boolean");

    /// <summary>A property of type <c>DateTimeOffset?</c>, read and written by <c>ValueKinds.Instant</c>.</summary>
    public static FieldType Instant { get; } = new("DateTimeOffset", "ValueKinds.Instant");

    /// <summary>A property of type <c>DateOnly?</c>, read and written by <c>ValueKinds.Date</c>.</summary>
    public static FieldType Date { get; } = new("DateOnly", "ValueKinds.Date");

    /// <summary>A property of type <c>Guid?</c>, read and written by <c>ValueKinds.Uuid</c>.</summary>
    public static FieldType Uuid { get; } = new("Guid", "ValueKinds.Uuid");

    /// <summary>A property of type <c>byte[]?</c>, read and written by <c>ValueKinds.Bytes</c>.</summary>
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
