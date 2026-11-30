using Wdc.Cube.Remote;
using WdcStore.Scopes;
using WdcStore.Scopes.Home;
using WdcStore.Scopes.Home.Admin;
using WdcStore.Scopes.Home.Admin.Amend;
using WdcStore.Scopes.Home.Cart;
using WdcStore.Scopes.Home.ProductDetail;
using WdcStore.Scopes.Wire;

namespace WdcStore.Presentation.Tests;

/// <summary>
/// The event codes the presenters bind are those the wires declare, on every screen: what a remote client sends runs
/// the action it means.
/// </summary>
public sealed class WireTests(StoreDatabaseFixture db) : IClassFixture<StoreDatabaseFixture>
{
    [Fact]
    public async Task EveryScreen_BindsTheCodesOfItsWire()
    {
        Assert.SkipWhen(db.Store is null, db.SkipReason);

        var shop = await Shop.Start(db);
        AssertInStep(shop);

        await shop.Login("fulano", "fulano");
        var home = Assert.IsType<HomeScope>(shop.App.Scope.Body);
        AssertInStep(shop);

        await shop.Do(() => home.Products!.OnOpenProduct(home.Products.Products[0].Id));
        var product = Assert.IsType<ProductScope>(home.Content);
        AssertInStep(shop);

        await shop.Do(() => product.OnAddToCart(1));
        await shop.Do(home.OnOpenCart);
        var cart = Assert.IsType<CartScope>(home.Content);
        Assert.NotEmpty(cart.Lines);
        AssertInStep(shop);

        await shop.Do(cart.OnBuy);
        AssertInStep(shop); // the receipt

        var manager = await Shop.LoggedIn(db, "gerente");
        var managerHome = Assert.IsType<HomeScope>(manager.App.Scope.Body);
        await manager.Do(managerHome.OnOpenAdmin);
        var admin = Assert.IsType<AdminScope>(managerHome.Content);
        AssertInStep(manager);

        await manager.Do(() => admin.OnOpenPurchase(admin.Purchases[0].Id));
        var amend = Assert.IsType<AmendScope>(admin.Content);
        Assert.NotEmpty(amend.Lines);
        AssertInStep(manager);
    }

    private static void AssertInStep(Shop shop)
    {
        var differences = WireCheck.Events(shop.App.Scope, StoreWires.Catalog);
        Assert.True(differences.Count == 0, string.Join(Environment.NewLine, differences));
    }
}
