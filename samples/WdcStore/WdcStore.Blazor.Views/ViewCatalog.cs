using Wdc.Cube.Blazor;
using WdcStore.Scopes;
using WdcStore.Scopes.Home;
using WdcStore.Scopes.Home.Admin;
using WdcStore.Scopes.Home.Admin.Amend;
using WdcStore.Scopes.Home.Cart;
using WdcStore.Scopes.Home.ProductDetail;
using WdcStore.Scopes.Home.Receipt;
using WdcStore.Scopes.Login;

namespace WdcStore.Blazor.Views;

/// <summary>Which component draws each scope that can land in a slot.</summary>
public static class ViewCatalog
{
    public static void Register(ViewRegistry views)
    {
        ArgumentNullException.ThrowIfNull(views);
        views
            .Register<RootScope, RootView>()
            .Register<LoginScope, LoginView>()
            .Register<HomeScope, HomeView>()
            .Register<ProductScope, ProductView>()
            .Register<CartScope, CartView>()
            .Register<ReceiptScope, ReceiptView>()
            .Register<AdminScope, AdminView>()
            .Register<AmendScope, AmendView>();
    }
}
