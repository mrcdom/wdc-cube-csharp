namespace Wdc.Cube.Remote.Blazor;

/// <summary>The client's side of the session's cipher (see <see cref="SessionCipher"/>): each socket agrees on a new key.</summary>
internal interface IClientCipher
{
    /// <summary>A new key pair; its public key, or <see langword="null"/> when this page cannot cipher (no Web Crypto).</summary>
    Task<string?> Offer();

    /// <summary>Agrees on the key with the host's public key.</summary>
    Task Accept(string hostKey);

    bool Ready { get; }

    Task<string> Cipher(string text);
}
