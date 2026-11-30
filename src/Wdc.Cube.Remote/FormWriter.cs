namespace Wdc.Cube.Remote;

/// <summary>
/// The form a remote view sends with an event: the arguments of the action, by the names the presenter reads them
/// with (<see cref="FormParam"/>). Numbers and flags go as JSON numbers and booleans, text as strings.
/// </summary>
public sealed class FormWriter
{
    private readonly Dictionary<string, object> _values = new(StringComparer.Ordinal);
    private readonly Func<string, string>? _cipher;

    /// <param name="cipher">Ciphers a secret with the session's key; none when there is no session key.</param>
    public FormWriter(Func<string, string>? cipher = null) => _cipher = cipher;

    /// <summary>The values written, by name.</summary>
    public IReadOnlyDictionary<string, object> Values => _values;

    public FormWriter Int32(string name, int value) => Put(name, value);

    public FormWriter Int64(string name, long value) => Put(name, value);

    public FormWriter Double(string name, double value) => Put(name, value);

    public FormWriter Decimal(string name, decimal value) => Put(name, value);

    public FormWriter Boolean(string name, bool value) => Put(name, value);

    public FormWriter Text(string name, string? value) => Put(name, value ?? string.Empty);

    /// <summary>Text ciphered with the session's key (a password).</summary>
    /// <exception cref="InvalidOperationException">There is no session key.</exception>
    public FormWriter Secret(string name, string? value)
    {
        var cipher = _cipher ?? throw new InvalidOperationException("A secret needs the session's key, and there is none yet.");
        return Put(name, string.IsNullOrEmpty(value) ? string.Empty : cipher(value));
    }

    private FormWriter Put(string name, object value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _values[name] = value;
        return this;
    }
}
