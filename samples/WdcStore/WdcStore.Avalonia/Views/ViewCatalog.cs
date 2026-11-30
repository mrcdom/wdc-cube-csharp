using Wdc.Cube.Avalonia;
using WdcStore.Presentation.Modules;
using WdcStore.Presentation.Modules.Home;
using WdcStore.Presentation.Modules.Home.Admin;
using WdcStore.Presentation.Modules.Home.Admin.Amend;
using WdcStore.Presentation.Modules.Home.Cart;
using WdcStore.Presentation.Modules.Home.ProductDetail;
using WdcStore.Presentation.Modules.Home.Products;
using WdcStore.Presentation.Modules.Home.Purchases;
using WdcStore.Presentation.Modules.Home.Receipt;
using WdcStore.Presentation.Modules.Login;
using WdcStore.Scopes;
using WdcStore.Scopes.Home;
using WdcStore.Scopes.Home.Admin;
using WdcStore.Scopes.Home.Admin.Amend;
using WdcStore.Scopes.Home.Cart;
using WdcStore.Scopes.Home.ProductDetail;
using WdcStore.Scopes.Home.Products;
using WdcStore.Scopes.Home.Purchases;
using WdcStore.Scopes.Home.Receipt;
using WdcStore.Scopes.Login;

namespace WdcStore.Avalonia.Views;

/// <summary>Which control draws each scope (the same list as the Blazor catalog, plus the panels and cart lines).</summary>
public static class ViewCatalog
{
    public static ScopeViewLocator Create() => new ScopeViewLocator()
        .Register<RootScope>(() => new RootView())
        .Register<LoginScope>(() => new LoginView())
        .Register<HomeScope>(() => new HomeView())
        .Register<ProductsPanelScope>(() => new ProductsPanelView())
        .Register<PurchasesPanelScope>(() => new PurchasesPanelView())
        .Register<ProductScope>(() => new ProductView())
        .Register<CartScope>(() => new CartView())
        .Register<CartLineScope>(() => new CartLineView())
        .Register<ReceiptScope>(() => new ReceiptView())
        .Register<AdminScope>(() => new AdminView())
        .Register<AmendScope>(() => new AmendView())
        .Register<AmendLineScope>(() => new AmendLineView());
}
