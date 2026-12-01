using Microsoft.Playwright;

namespace WdcStore.Browser.Tests;

/// <summary>
/// One Chromium for the whole test run. Without the browser installed, the tests are skipped and say how to install
/// it.
/// </summary>
public sealed class ChromiumFixture : IAsyncLifetime
{
    private IPlaywright? _playwright;

    public IBrowser? Browser { get; private set; }

    public string? SkipReason { get; private set; }

    public async ValueTask InitializeAsync()
    {
        // The first load of the WebAssembly app, in Debug, takes longer than Playwright's 5 seconds.
        Assertions.SetDefaultExpectTimeout(30_000);
        _playwright = await Playwright.CreateAsync();
        try
        {
            Browser = await _playwright.Chromium.LaunchAsync();
        }
        catch (PlaywrightException e) when (e.Message.Contains("Executable doesn't exist", StringComparison.Ordinal))
        {
            SkipReason = "Chromium for Playwright is not installed (see samples/WdcStore/WdcStore.Browser.Tests/README.md)";
        }
    }

    /// <summary>A page in a context of its own (its own session storage and history), in English.</summary>
    public async Task<IPage> NewPage(Uri address)
    {
        var context = await Browser!.NewContextAsync(new() { BaseURL = address.ToString(), Locale = "en-US" });
        return await context.NewPageAsync();
    }

    public async ValueTask DisposeAsync()
    {
        if (Browser is not null)
        {
            await Browser.DisposeAsync();
        }

        _playwright?.Dispose();
    }
}
