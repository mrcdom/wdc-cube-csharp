using System.Globalization;

namespace Wdc.Cube;

/// <summary>
/// An argument of an action bound with an event code, read from the form a remote view sends:
/// <c>Action(2, FormParam.Int32("p.quantity"), OnChangeQuantity)</c>.
/// </summary>
public abstract class FormParam
{
    private protected FormParam(string name, FormKind kind)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name;
        Kind = kind;
    }

    /// <summary>The name of the value in the form.</summary>
    public string Name { get; }

    /// <summary>How the value is read.</summary>
    public FormKind Kind { get; }

    /// <summary>A whole number; a missing or malformed one fails the event.</summary>
    public static FormParam<int> Int32(string name) =>
        new(name, FormKind.Int32, text => int.Parse(text, NumberStyles.Integer, CultureInfo.InvariantCulture));

    /// <summary>A whole number; a missing or malformed one fails the event.</summary>
    public static FormParam<long> Int64(string name) =>
        new(name, FormKind.Int64, text => long.Parse(text, NumberStyles.Integer, CultureInfo.InvariantCulture));

    /// <summary>A number; a missing or malformed one fails the event.</summary>
    public static FormParam<double> Double(string name) =>
        new(name, FormKind.Double, text => double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture));

    /// <summary>A number; a missing or malformed one fails the event.</summary>
    public static FormParam<decimal> Decimal(string name) =>
        new(name, FormKind.Decimal, text => decimal.Parse(text, NumberStyles.Number, CultureInfo.InvariantCulture));

    /// <summary><c>true</c> or <c>false</c>; anything else fails the event.</summary>
    public static FormParam<bool> Boolean(string name) =>
        new(name, FormKind.Boolean, text => bool.Parse(text));

    /// <summary>Text; a missing one is empty.</summary>
    public static FormParam<string> Text(string name) =>
        new(name, FormKind.Text, text => text, missing: string.Empty);

    /// <summary>Text the view ciphered with the session's key (a password), deciphered; a missing one is empty.</summary>
    public static FormParam<string> Secret(string name) =>
        new(name, FormKind.Secret, text => text, missing: string.Empty, ciphered: true);
}

/// <summary>An argument of type <typeparamref name="T"/>, read from a form (see <see cref="FormParam"/>).</summary>
public sealed class FormParam<T> : FormParam
{
    private readonly Func<string, T> _parse;
    private readonly bool _hasMissingValue;
    private readonly T _missing;
    private readonly bool _ciphered;

    internal FormParam(string name, FormKind kind, Func<string, T> parse)
        : base(name, kind)
    {
        _parse = parse;
        _missing = default!;
    }

    internal FormParam(string name, FormKind kind, Func<string, T> parse, T missing, bool ciphered = false)
        : base(name, kind)
    {
        _parse = parse;
        _hasMissingValue = true;
        _missing = missing;
        _ciphered = ciphered;
    }

    /// <summary>The value in <paramref name="form"/>.</summary>
    /// <exception cref="FormatException">The value is missing or malformed.</exception>
    public T Read(FormData form)
    {
        ArgumentNullException.ThrowIfNull(form);
        var text = form[Name];
        if (string.IsNullOrEmpty(text))
        {
            return _hasMissingValue ? _missing : throw new FormatException($"The form has no value for '{Name}'.");
        }

        if (_ciphered)
        {
            text = form.Decipher(text);
        }

        try
        {
            return _parse(text);
        }
        catch (Exception e) when (e is FormatException or OverflowException)
        {
            throw new FormatException($"The value of '{Name}' is not a {Kind}.", e);
        }
    }
}
