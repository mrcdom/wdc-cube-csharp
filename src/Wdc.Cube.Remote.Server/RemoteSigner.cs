using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace Wdc.Cube.Remote.Server;

/// <summary>
/// The host's signatures (HMAC-SHA256 with a key only the servers hold): of the session ids it hands out, and of the
/// addresses it sends the clients. A client can neither make a session id nor send the application to an address the
/// host did not give it.
/// </summary>
internal sealed class RemoteSigner(byte[] key)
{
    private readonly byte[] _key = key.Length >= 32 ? [.. key] : throw new ArgumentException("The key must have 32 bytes or more.", nameof(key));

    public string Sign(string text) => Base64Url.EncodeToString(HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(text)));

    public bool Verify(string text, string signature) =>
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(Sign(text)), Encoding.UTF8.GetBytes(signature));

    /// <summary>A new session id: a random part and its signature, <c>&lt;random&gt;.&lt;signature&gt;</c>.</summary>
    public string NewSessionId()
    {
        var random = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        return $"{random}.{Sign(random)}";
    }

    /// <summary>Whether <paramref name="id"/> is a session id this host made.</summary>
    public bool IsSessionId(string? id)
    {
        var dot = id?.IndexOf('.', StringComparison.Ordinal) ?? -1;
        return dot > 0 && Verify(id![..dot], id[(dot + 1)..]);
    }
}
