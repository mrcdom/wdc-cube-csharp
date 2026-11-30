namespace Wdc.Generators;

/// <summary>
/// A value of the form an event sends: an argument of the scope's action, by the name the presenter reads it with
/// (<c>FormParam.Int32("p.quantity")</c>).
/// </summary>
public sealed class Param
{
    private Param(string name, string kind, string typeName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name;
        Kind = kind;
        TypeName = typeName;
    }

    /// <summary>The name in the form.</summary>
    internal string Name { get; }

    /// <summary>The method of <c>FormParam</c> and <c>FormWriter</c> that reads and writes it.</summary>
    internal string Kind { get; }

    /// <summary>The C# type of the argument.</summary>
    internal string TypeName { get; }

    public static Param Int32(string name) => new(name, "Int32", "int");

    public static Param Int64(string name) => new(name, "Int64", "long");

    public static Param Double(string name) => new(name, "Double", "double");

    public static Param Decimal(string name) => new(name, "Decimal", "decimal");

    public static Param Boolean(string name) => new(name, "Boolean", "bool");

    public static Param Text(string name) => new(name, "Text", "string");

    /// <summary>Text ciphered with the session's key on its way (a password).</summary>
    public static Param Secret(string name) => new(name, "Secret", "string");
}
