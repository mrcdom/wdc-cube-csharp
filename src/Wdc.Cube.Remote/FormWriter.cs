namespace Wdc.Cube.Remote;

/// <summary>
/// The form a remote view sends with an event: the arguments of the action, by the names the presenter reads them
/// with (<see cref="FormParam"/>). Numbers and flags go as JSON numbers and booleans, text as strings, and a secret
/// as a <see cref="FormSecret"/>, which the client ciphers with the session's key when it sends the form.
/// </summary>
public sealed class FormWriter
{
    private readonly Dictionary<string, object> _values = new(StringComparer.Ordinal);

    /// <summary>The values written, by name.</summary>
    public IReadOnlyDictionary<string, object> Values => _values;

    public FormWriter Int32(string name, int value) => Put(name, value);

    public FormWriter Int64(string name, long value) => Put(name, value);

    public FormWriter Double(string name, double value) => Put(name, value);

    public FormWriter Decimal(string name, decimal value) => Put(name, value);

    public FormWriter Boolean(string name, bool value) => Put(name, value);

    public FormWriter Text(string name, string? value) => Put(name, value ?? string.Empty);

    /// <summary>Text to be ciphered with the session's key on its way (a password).</summary>
    public FormWriter Secret(string name, string? value) => Put(name, new FormSecret(value ?? string.Empty));

    private FormWriter Put(string name, object value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _values[name] = value;
        return this;
    }
}
