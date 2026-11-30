using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace WdcStore.Browser.Tests;

/// <summary>
/// What only a real browser shows, the same on every host: the views' JavaScript, the session kept in the browser
/// across a reload, and the browser's Back and Forward walking the application's history.
/// </summary>
public abstract class StoreFlowsTestsBase<TProgram>(StoreHost<TProgram> host, ChromiumFixture chromium)
    : IClassFixture<StoreHost<TProgram>>
    where TProgram : class
{
    private const string CoffeeMaker = "Italian Design Coffee Maker";

    [Fact]
    public async Task SignIn_WithAWrongPassword_SaysSo()
    {
        var page = await Open();

        await SignIn(page, "beotrano", "wrong");

        await Expect(page.GetByText("Username or password not recognized!")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Buying_GoesFromTheProductToTheReceipt()
    {
        var page = await Open();
        await SignIn(page, "fulano", "fulano");

        await OpenTheCoffeeMaker(page);
        await page.GetByRole(AriaRole.Button, new() { Name = "+", Exact = true }).ClickAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Add to Cart" }).ClickAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Cart", Exact = true }).ClickAsync();

        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Shopping Cart" })).ToBeVisibleAsync();
        await Expect(page.GetByText("$399.98").First).ToBeVisibleAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Buy", Exact = true }).ClickAsync();

        await Expect(page.GetByText("Purchase completed successfully!")).ToBeVisibleAsync();
        await Expect(page.GetByText("$399.98").First).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Reload_KeepsTheSessionAndThePlace()
    {
        var page = await Open();
        await SignIn(page, "fulano", "fulano");
        await OpenTheCoffeeMaker(page);

        await page.ReloadAsync();

        await Expect(page.GetByText("Hello, John Doe")).ToBeVisibleAsync();
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = CoffeeMaker })).ToBeVisibleAsync();
    }

    [Fact]
    public async Task BackAndForward_WalkTheApplicationsHistory()
    {
        var page = await Open();
        await SignIn(page, "fulano", "fulano");
        await OpenTheCoffeeMaker(page);

        await page.GoBackAsync();
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Products" })).ToBeVisibleAsync();
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = CoffeeMaker })).ToBeHiddenAsync();

        await page.GoForwardAsync();
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = CoffeeMaker })).ToBeVisibleAsync();
    }

    private async Task<IPage> Open()
    {
        if ((chromium.SkipReason ?? host.SkipReason) is { } reason)
        {
            Assert.Skip(reason);
        }

        var page = await chromium.NewPage(host.Address);
        await page.GotoAsync("/");
        return page;
    }

    /// <summary>Opens the product from its card (a purchase of it, in the purchases panel, names it too).</summary>
    private static async Task OpenTheCoffeeMaker(IPage page)
    {
        await page.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("^" + CoffeeMaker) }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = CoffeeMaker })).ToBeVisibleAsync();
    }

    private static async Task SignIn(IPage page, string userName, string password)
    {
        await page.GetByLabel("Username").FillAsync(userName);
        await page.GetByLabel("Password").FillAsync(password);
        await page.GetByRole(AriaRole.Button, new() { Name = "Sign in" }).ClickAsync();
        if (password == userName)
        {
            await Expect(page.GetByRole(AriaRole.Button, new() { Name = "Sign out" })).ToBeVisibleAsync();
        }
    }
}
