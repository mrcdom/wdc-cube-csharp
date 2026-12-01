namespace Wdc.Generators;

/// <summary>
/// A value of the form an event sends: an argument of the scope's action, by the name the presenter reads it with
/// (<c>FormParam.Int32("p.quantity")</c>).
/// </summary>
internal sealed class Param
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

    /// <summary>An argument of type <c>int</c>, read with <c>FormParam.Int32</c>.</summary>
    public static Param Int32(string name) => new(name, "Int32", "int");

    /// <summary>An argument of type <c>long</c>, read with <c>FormParam.Int64</c>.</summary>
    public static Param Int64(string name) => new(name, "Int64", "long");

    /// <summary>An argument of type <c>double</c>, read with <c>FormParam.Double</c>.</summary>
    public static Param Double(string name) => new(name, "Double", "double");

    /// <summary>An argument of type <c>decimal</c>, read with <c>FormParam.Decimal</c>.</summary>
    public static Param Decimal(string name) => new(name, "Decimal", "decimal");

    /// <summary>An argument of type <c>bool</c>, read with <c>FormParam.Boolean</c>.</summary>
    public static Param Boolean(string name) => new(name, "Boolean", "bool");

    /// <summary>An argument of type <c>string</c>, read with <c>FormParam.Text</c>.</summary>
    public static Param Text(string name) => new(name, "Text", "string");

    /// <summary>Text ciphered with the session's key on its way (a password).</summary>
    public static Param Secret(string name) => new(name, "Secret", "string");
}
