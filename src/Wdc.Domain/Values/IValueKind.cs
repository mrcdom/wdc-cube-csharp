using System.Text.Json;

namespace Wdc.Domain;

/// <summary>The untyped view of a <see cref="ValueKind{T}"/>, for code that only moves values around.</summary>
public interface IValueKind
{
    /// <summary>The kind's name (<c>Int64</c>, <c>String</c>, the enum's type name...).</summary>
    string Name { get; }

    /// <summary>The CLR type of the values, without the nullable wrapper.</summary>
    Type ClrType { get; }

    /// <summary>The names an enum kind travels as, in the order of their values; <see langword="null"/> for any other kind.</summary>
    IReadOnlyList<string>? Choices { get; }

    /// <summary>A boxed value as a database parameter; null stays null.</summary>
    object? ToDatabaseObject(object? value);

    /// <summary>The boxed value from a database column.</summary>
    object? FromDatabaseObject(object? value);

    /// <summary>Writes a value of this kind (or null) as a JSON value.</summary>
    void WriteObject(Utf8JsonWriter writer, object? value);
}
