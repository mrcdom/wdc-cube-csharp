namespace Wdc.Generators;

/// <summary>
/// The type of a field of a scope on the wire. Numbers, flags and text are read as their default (0, false, empty)
/// when they do not come, unless <see cref="Optional"/>; a message or a value as <see langword="null"/>; a list as
/// empty.
/// </summary>
public sealed class WireType
{
    private WireType(WireKind kind, string typeName, string? @namespace = null, WireType? element = null, bool optional = false)
    {
        Kind = kind;
        TypeName = typeName;
        Namespace = @namespace;
        Element = element;
        IsOptional = optional;
    }

    /// <summary>A 32-bit integer: <c>int</c>, 0 when it does not come.</summary>
    public static WireType Int32 { get; } = new(WireKind.Int32, "int");

    /// <summary>A 64-bit integer: <c>long</c>, 0 when it does not come.</summary>
    public static WireType Int64 { get; } = new(WireKind.Int64, "long");

    /// <summary>A double-precision number: <c>double</c>, 0 when it does not come.</summary>
    public static WireType Double { get; } = new(WireKind.Double, "double");

    /// <summary>A decimal number: <c>decimal</c>, 0 when it does not come.</summary>
    public static WireType Decimal { get; } = new(WireKind.Decimal, "decimal");

    /// <summary>A flag: <c>bool</c>, false when it does not come.</summary>
    public static WireType Boolean { get; } = new(WireKind.Boolean, "bool");

    /// <summary>Text: <c>string</c>, empty when it does not come.</summary>
    public static WireType Text { get; } = new(WireKind.Text, "string");

    /// <summary>An instant: <c>DateTimeOffset</c>.</summary>
    public static WireType Instant { get; } = new(WireKind.Instant, "DateTimeOffset");

    /// <summary>A calendar date: <c>DateOnly</c>.</summary>
    public static WireType Date { get; } = new(WireKind.Date, "DateOnly");

    /// <summary>A message to translate (<c>Message?</c>).</summary>
    public static WireType Message { get; } = new(WireKind.Message, "Message", optional: true);

    /// <summary>The same type, <see langword="null"/> when it does not come (<c>int?</c>, <c>string?</c>).</summary>
    public WireType Optional => Kind is WireKind.Message or WireKind.Value or WireKind.List
        ? throw new ModelException($"A {TypeName} is optional already, or cannot be.")
        : new WireType(Kind, TypeName, Namespace, Element, optional: true);

    internal WireKind Kind { get; }

    /// <summary>The C# type, without the <c>?</c>.</summary>
    internal string TypeName { get; }

    internal string? Namespace { get; }

    internal WireType? Element { get; }

    internal bool IsOptional { get; }

    /// <summary>An enum written by hand, sent by name.</summary>
    public static WireType Enum(string name, string @namespace)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(@namespace);
        return new WireType(WireKind.Enum, name, @namespace);
    }

    /// <summary>A value with fields of its own (a record), described with <see cref="ScopeModel.Value"/>.</summary>
    public static WireType Value(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return new WireType(WireKind.Value, name, optional: true);
    }

    /// <summary>A list (<c>IReadOnlyList&lt;T&gt;</c>) of texts, messages or values.</summary>
    public static WireType ListOf(WireType element)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (element.Kind is not (WireKind.Text or WireKind.Message or WireKind.Value) || (element.IsOptional && element.Kind == WireKind.Text))
        {
            throw new ModelException("A list on the wire holds texts, messages or values.");
        }

        return new WireType(WireKind.List, $"IReadOnlyList<{element.TypeName}>", element: element);
    }
}

internal enum WireKind
{
    Int32,
    Int64,
    Double,
    Decimal,
    Boolean,
    Text,
    Instant,
    Date,
    Enum,
    Message,
    Value,
    List,
}
