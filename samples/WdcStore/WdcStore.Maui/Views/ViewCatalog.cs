using Wdc.Cube.Maui;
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

namespace WdcStore.Maui.Views;

/// <summary>Which component draws each scope (the same list as the Avalonia catalog).</summary>
public static class ViewCatalog
{
    public static ScopeViewCatalog Create() => new ScopeViewCatalog()
        .Register<RootScope, RootView>()
        .Register<LoginScope, LoginView>()
        .Register<HomeScope, HomeView>()
        .Register<ProductsPanelScope, ProductsPanelView>()
        .Register<PurchasesPanelScope, PurchasesPanelView>()
        .Register<ProductScope, ProductView>()
        .Register<CartScope, CartView>()
        .Register<CartLineScope, CartLineView>()
        .Register<ReceiptScope, ReceiptView>()
        .Register<AdminScope, AdminView>()
        .Register<AmendScope, AmendView>()
        .Register<AmendLineScope, AmendLineView>();
}
