using System.Runtime.Versioning;

namespace Wdc.Cube.Remote.Blazor;

/// <summary>The cipher of .NET, for a client outside the browser (and the tests).</summary>
[UnsupportedOSPlatform("browser")]
internal sealed class DotNetClientCipher(string sessionId) : IClientCipher, IDisposable
{
    private readonly SessionCipher _cipher = new(sessionId);

    public bool Ready => _cipher.Ready;

    public Task<string?> Offer() => Task.FromResult<string?>(_cipher.Offer());

    public Task Accept(string hostKey)
    {
        _cipher.Accept(hostKey);
        return Task.CompletedTask;
    }

    public Task<string> Cipher(string text) => Task.FromResult(_cipher.Cipher(text));

    public void Dispose() => _cipher.Dispose();
}
