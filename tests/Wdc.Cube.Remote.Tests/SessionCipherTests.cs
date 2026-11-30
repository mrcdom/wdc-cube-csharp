using System.Security.Cryptography;

namespace Wdc.Cube.Remote.Tests;

/// <summary>The session's cipher: the same scheme as the browser's Web Crypto client and the Kotlin host.</summary>
public sealed class SessionCipherTests
{
    // Made with Web Crypto (Node), the way the TypeScript client derives the key and ciphers a value. Test keys only.
    private const string SessionId = "AbCdEf0123456789";
    private const string ClientKey =
        "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEVPGOTDjRDVINiGmNA32rJIjQ03U8N2aFIi5kGshZyhgP4Am1MKI/IBmuhtIK6sEbveRGoxF4jSN+u+ZR74sH1g==";
    private const string HostPrivateKey =
        "MIGHAgEAMBMGByqGSM49AgEGCCqGSM49AwEHBG0wawIBAQQgdK3ilGEIqvHY6D5Qymc7cd8yuYym3otbn45Ono3qfS+hRANCAAS2x0wCRUQWaLCOr3Oyl2nrgNnNA2+nhitRb0wDwqT3d00h5MopGLCrJquhYcr4wju6+vlFW6JaENsff1izuopD";
    private const string CipheredByTheBrowser = "z+xSfAZdOSPBm/dSJc/0J2IJOblYZ3CkIajx8rcLQARWFrZNX4g=";

    [Fact]
    public void TheHost_DeciphersWhatWebCryptoCiphered()
    {
        using var host = new SessionCipher(SessionId, () =>
        {
            var pair = ECDiffieHellman.Create();
            pair.ImportPkcs8PrivateKey(Convert.FromBase64String(HostPrivateKey), out _);
            return pair;
        });

        host.Handshake(ClientKey);

        Assert.Equal("pässwörd", host.Decipher(CipheredByTheBrowser));
    }

    [Fact]
    public void BothSides_AgreeOnTheKey()
    {
        using var client = new SessionCipher(SessionId);
        using var host = new SessionCipher(SessionId);

        client.Accept(host.Handshake(client.Offer()));

        Assert.True(client.Ready);
        Assert.Equal("secret", host.Decipher(client.Cipher("secret")));
        Assert.Equal("back", client.Decipher(host.Cipher("back")));
        Assert.NotEqual(client.Cipher("secret"), client.Cipher("secret")); // a new IV each time
    }

    [Fact]
    public void AnotherSession_OrAChangedByte_DoesNotDecipher()
    {
        using var client = new SessionCipher(SessionId);
        using var host = new SessionCipher("another session");
        client.Accept(host.Handshake(client.Offer()));
        Assert.ThrowsAny<CryptographicException>(() => host.Decipher(client.Cipher("secret")));

        using var right = new SessionCipher(SessionId);
        using var peer = new SessionCipher(SessionId);
        peer.Accept(right.Handshake(peer.Offer()));
        var bytes = Convert.FromBase64String(peer.Cipher("secret"));
        bytes[^1] ^= 1;
        Assert.ThrowsAny<CryptographicException>(() => right.Decipher(Convert.ToBase64String(bytes)));
    }

    [Fact]
    public void NoKey_NoCipher()
    {
        using var cipher = new SessionCipher(SessionId);
        Assert.False(cipher.Ready);
        Assert.Throws<InvalidOperationException>(() => cipher.Cipher("x"));
        Assert.Throws<InvalidOperationException>(() => cipher.Accept(ClientKey));
    }

    [Fact]
    public void AKeyOfAnotherCurve_IsRefused()
    {
        using var p384 = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP384);
        using var host = new SessionCipher(SessionId);
        Assert.ThrowsAny<CryptographicException>(() => host.Handshake(Convert.ToBase64String(p384.ExportSubjectPublicKeyInfo())));
    }
}
