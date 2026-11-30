using Microsoft.JSInterop;

namespace Wdc.Cube.Remote.Blazor;

/// <summary>The session's cipher in the browser, through Web Crypto (.NET has neither ECDH nor AES-GCM there).</summary>
internal sealed class WebCryptoCipher(IJSObjectReference module, string sessionId) : IClientCipher
{
    public bool Ready { get; private set; }

    public async Task<string?> Offer()
    {
        Ready = false;
        try
        {
            return await module.InvokeAsync<string?>("offer");
        }
        catch (JSException)
        {
            return null; // nothing to cipher with: the client says so
        }
    }

    public async Task Accept(string hostKey)
    {
        try
        {
            await module.InvokeVoidAsync("accept", hostKey, sessionId);
            Ready = true;
        }
        catch (JSException)
        {
            Ready = false; // a secret would go out plain: the client refuses to send it
        }
    }

    public async Task<string> Cipher(string text)
    {
        try
        {
            return await module.InvokeAsync<string>("cipher", text);
        }
        catch (JSException caught)
        {
            throw new InvalidOperationException("The browser could not cipher a secret.", caught);
        }
    }
}
