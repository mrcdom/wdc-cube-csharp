namespace Wdc.Cube;

/// <summary>
/// The values a remote view sends with an event (what the user typed), by name and as text. The actions bound with an
/// event code read their arguments from here (<see cref="FormParam"/>).
/// </summary>
public sealed class FormData
{
    private readonly IReadOnlyDictionary<string, string?> _values;
    private readonly Func<string, string>? _decipher;

    /// <param name="values">The values, by name.</param>
    /// <param name="decipher">Deciphers a value the view ciphered with the session's key; none when there is no session key.</param>
    public FormData(IReadOnlyDictionary<string, string?> values, Func<string, string>? decipher = null)
    {
        ArgumentNullException.ThrowIfNull(values);
        _values = values;
        _decipher = decipher;
    }

    /// <summary>No values.</summary>
    public static FormData Empty { get; } = new(new Dictionary<string, string?>());

    /// <summary>The value of <paramref name="name"/> as it came, or <see langword="null"/>.</summary>
    public string? this[string name] => _values.GetValueOrDefault(name);

    /// <summary>Deciphers a value the view ciphered with the session's key.</summary>
    /// <exception cref="InvalidOperationException">There is no session key.</exception>
    public string Decipher(string value) =>
        _decipher is { } decipher
            ? decipher(value)
            : throw new InvalidOperationException("A ciphered value came, but there is no session key to decipher it.");
}
