namespace Wdc.Cube.Codec;

/// <summary>Base64url without padding (RFC 4648 §5).</summary>
public static class Base64Url
{
    /// <summary>The bytes as Base64url, without padding.</summary>
    public static string Encode(ReadOnlySpan<byte> bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    /// <summary>The bytes of a Base64url text, with or without padding.</summary>
    /// <exception cref="FormatException">The text is not Base64url.</exception>
    public static byte[] Decode(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var standard = text.Replace('-', '+').Replace('_', '/');
        return Convert.FromBase64String(standard.PadRight(standard.Length + ((4 - (standard.Length % 4)) % 4), '='));
    }
}
