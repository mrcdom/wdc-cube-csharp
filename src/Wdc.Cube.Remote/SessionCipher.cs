using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;

namespace Wdc.Cube.Remote;

/// <summary>
/// The cipher of a session's secrets (a password typed in a form), on top of TLS. Each side makes an ephemeral ECDH
/// P-256 key pair, and the key is derived from the shared secret with HKDF-SHA256 (the session id as salt). A value is
/// ciphered with AES-256-GCM, with a random 12-byte IV in front: <c>Base64(IV ‖ ciphertext ‖ tag)</c>. No key outlives
/// the session.
/// </summary>
/// <remarks>The browser has none of these algorithms in .NET: a client there uses Web Crypto, with the same scheme.</remarks>
[UnsupportedOSPlatform("browser")]
public sealed class SessionCipher : IDisposable
{
    /// <summary>What the derived key is for, and the version of the scheme.</summary>
    public const string KeyInfo = "wdc-cube-remote/aes-256-gcm/v1";

    private const int IvSize = 12;
    private const int TagSize = 16;

    private readonly byte[] _salt;
    private readonly Func<ECDiffieHellman> _newKeyPair;
    private ECDiffieHellman? _offered;
    private byte[]? _key;

    /// <param name="sessionId">The id of the session, which salts the key.</param>
    public SessionCipher(string sessionId)
        : this(sessionId, () => ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256))
    {
    }

    internal SessionCipher(string sessionId, Func<ECDiffieHellman> newKeyPair)
    {
        ArgumentException.ThrowIfNullOrEmpty(sessionId);
        _salt = Encoding.UTF8.GetBytes(sessionId);
        _newKeyPair = newKeyPair;
    }

    /// <summary>Whether a key was agreed: values can be ciphered.</summary>
    public bool Ready => _key is not null;

    /// <summary>
    /// The host's side: agrees on a new key with the client's public key (Base64 SubjectPublicKeyInfo) and returns its
    /// own, in the same form. A later handshake replaces the key.
    /// </summary>
    /// <exception cref="CryptographicException">The client's key is not a P-256 public key.</exception>
    public string Handshake(string clientKey)
    {
        using var pair = _newKeyPair();
        _key = Agree(pair, clientKey);
        return Convert.ToBase64String(pair.ExportSubjectPublicKeyInfo());
    }

    /// <summary>The client's side, first: a new key pair, whose public key goes to the host.</summary>
    public string Offer()
    {
        _offered?.Dispose();
        _offered = _newKeyPair();
        return Convert.ToBase64String(_offered.ExportSubjectPublicKeyInfo());
    }

    /// <summary>The client's side, then: agrees on the key with the host's public key.</summary>
    /// <exception cref="InvalidOperationException">No key was offered.</exception>
    public void Accept(string hostKey)
    {
        var pair = _offered ?? throw new InvalidOperationException("Offer a key before accepting the host's.");
        _key = Agree(pair, hostKey);
        pair.Dispose();
        _offered = null;
    }

    /// <summary>Ciphers <paramref name="text"/> with a new random IV.</summary>
    public string Cipher(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var plain = Encoding.UTF8.GetBytes(text);
        var result = new byte[IvSize + plain.Length + TagSize];
        var iv = result.AsSpan(0, IvSize);
        RandomNumberGenerator.Fill(iv);
        using var aes = new AesGcm(Key(), TagSize);
        aes.Encrypt(iv, plain, result.AsSpan(IvSize, plain.Length), result.AsSpan(IvSize + plain.Length));
        return Convert.ToBase64String(result);
    }

    /// <summary>Deciphers what <see cref="Cipher"/> (or the other side) made.</summary>
    /// <exception cref="CryptographicException">The value was changed, or ciphered with another key.</exception>
    public string Decipher(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        var data = Convert.FromBase64String(value);
        if (data.Length < IvSize + TagSize)
        {
            throw new CryptographicException("Too short to be a ciphered value.");
        }

        var length = data.Length - IvSize - TagSize;
        var plain = new byte[length];
        using var aes = new AesGcm(Key(), TagSize);
        aes.Decrypt(data.AsSpan(0, IvSize), data.AsSpan(IvSize, length), data.AsSpan(IvSize + length), plain);
        return Encoding.UTF8.GetString(plain);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _offered?.Dispose();
        _offered = null;
        if (_key is not null)
        {
            CryptographicOperations.ZeroMemory(_key);
            _key = null;
        }
    }

    private byte[] Agree(ECDiffieHellman pair, string otherKey)
    {
        ArgumentException.ThrowIfNullOrEmpty(otherKey);
        using var other = ECDiffieHellman.Create();
        other.ImportSubjectPublicKeyInfo(Convert.FromBase64String(otherKey), out _);
        if (other.KeySize != 256)
        {
            throw new CryptographicException("The other side's key is not a P-256 key.");
        }

        var shared = pair.DeriveRawSecretAgreement(other.PublicKey);
        try
        {
            return HKDF.DeriveKey(HashAlgorithmName.SHA256, shared, 32, _salt, Encoding.UTF8.GetBytes(KeyInfo));
        }
        finally
        {
            CryptographicOperations.ZeroMemory(shared);
        }
    }

    private byte[] Key() => _key ?? throw new InvalidOperationException("No session key yet: the handshake did not run.");
}
