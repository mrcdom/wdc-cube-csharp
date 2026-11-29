using Wdc.Cube.Blazor;
using WdcStore.Presentation.Modules;
using WdcStore.Presentation.Modules.Home;
using WdcStore.Presentation.Modules.Home.Admin;
using WdcStore.Presentation.Modules.Home.Admin.Amend;
using WdcStore.Presentation.Modules.Home.Cart;
using WdcStore.Presentation.Modules.Home.ProductDetail;
using WdcStore.Presentation.Modules.Home.Receipt;
using WdcStore.Presentation.Modules.Login;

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
