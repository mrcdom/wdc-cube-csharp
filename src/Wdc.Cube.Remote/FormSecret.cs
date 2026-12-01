namespace Wdc.Cube.Remote;

/// <summary>
/// A value of a form that goes ciphered with the session's key (a password): the client ciphers it when it sends the
/// form. It never shows its text.
/// </summary>
public sealed class FormSecret(string text)
{
    /// <summary>The text, before it is ciphered.</summary>
    public string Text { get; } = text ?? string.Empty;

    /// <summary>A placeholder, never the text (so a log does not show it).</summary>
    public override string ToString() => "(secret)";
}
