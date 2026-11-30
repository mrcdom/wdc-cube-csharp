using Wdc.Generators;

namespace WdcStore.Generators;

/// <summary>
/// How the store's scopes travel to a remote client: what generate.cs writes in WdcStore.Scopes/Wire. The vids are
/// those of the Kotlin store where the screen is the same one; the administration has its own.
/// </summary>
public static class StoreScopes
{
    private const string Scopes = "WdcStore.Scopes";

    /// <summary>Where the wires go, from the folder of the sample.</summary>
    public static WireLayout Layout(string sample) =>
        new("WdcStore.Generators/StoreScopes.cs", Path.Combine(sample, "WdcStore.Scopes", "Wire"), Scopes + ".Wire", "StoreWires");

    public static ScopeModel Describe()
    {
        var model = new ScopeModel();
        Frame(model);
        Home(model);
        Admin(model);
        return model;
    }

    private static void Frame(ScopeModel model)
    {
        model.Scope("RootScope", vid: "f2d345c4a610", Scopes)
            .View("Body")
            .Field("ErrorMessage", WireType.Message)
            .Action("OnDismissError", code: 1);

        model.Scope("LoginScope", vid: "c677cda52d14", Scopes + ".Login")
            .Field("UserName", WireType.Text.Optional)
            .Field("ErrorMessage", WireType.Message)
            .Field("Loading", WireType.Boolean)
            .Action("OnEnter", code: 1, Param.Text("p.userName"), Param.Secret("p.password"));
    }

    private static void Home(ScopeModel model)
    {
        const string home = Scopes + ".Home";

        model.Scope("HomeScope", vid: "473dbdd7a36a", home)
            .Field("Greeting", WireType.Message)
            .Field("CartCount", WireType.Int32)
            .View("Content")
            .View("Products", of: "ProductsPanelScope")
            .View("Purchases", of: "PurchasesPanelScope")
            .Field("ShowAdmin", WireType.Boolean)
            .Action("OnOpenCart", code: 1)
            .Action("OnOpenAdmin", code: 2)
            .Action("OnExit", code: 3)
            .Action("OnHome", code: 4);

        model.Value("ProductCard", home + ".Products")
            .Field("Id", WireType.Int64)
            .Field("Name", WireType.Text)
            .Field("PriceLabel", WireType.Text)
            .Field("ImageUrl", WireType.Text);

        model.Scope("ProductsPanelScope", vid: "a1b2c3d4e5f6", home + ".Products")
            .Field("Products", WireType.ListOf(WireType.Value("ProductCard")))
            .Field("Loading", WireType.Boolean)
            .Field("CountLabel", WireType.Message)
            .Action("OnOpenProduct", code: 1, Param.Int64("p.productId"));

        model.Value("PurchaseCard", home + ".Purchases")
            .Field("Id", WireType.Int64)
            .Field("DateLabel", WireType.Message)
            .Field("ItemsLabel", WireType.Text)
            .Field("TotalLabel", WireType.Text);

        model.Scope("PurchasesPanelScope", vid: "b3c4d5e6f7a8", home + ".Purchases")
            .Field("Purchases", WireType.ListOf(WireType.Value("PurchaseCard")))
            .Field("Loading", WireType.Boolean)
            .Field("CountLabel", WireType.Message)
            .Field("PageLabel", WireType.Message)
            .Field("HasPrevious", WireType.Boolean)
            .Field("HasNext", WireType.Boolean)
            .Action("OnOpenReceipt", code: 1, Param.Int64("p.purchaseId"))
            .Action("OnPrevious", code: 2)
            .Action("OnNext", code: 3);

        model.Scope("ProductScope", vid: "48b693f67410", home + ".ProductDetail")
            .Field("ProductId", WireType.Int64)
            .Field("Name", WireType.Text)
            .Field("DescriptionItems", WireType.ListOf(WireType.Text))
            .Field("PriceLabel", WireType.Text)
            .Field("ImageUrl", WireType.Text)
            .Field("ErrorMessage", WireType.Message)
            .Action("OnAddToCart", code: 1, Param.Int32("p.quantity"))
            .Action("OnBack", code: 2);

        model.Scope("CartLineScope", vid: "5d9e3c7a1f42", home + ".Cart")
            .Field("ProductId", WireType.Int64)
            .Field("Name", WireType.Text)
            .Field("PriceLabel", WireType.Text)
            .Field("Quantity", WireType.Int32)
            .Field("ImageUrl", WireType.Text)
            .Action("OnRemove", code: 1)
            .Action("OnChangeQuantity", code: 2, Param.Int32("p.quantity"));

        model.Scope("CartScope", vid: "7eb485e5f843", home + ".Cart")
            .Views("Lines", of: "CartLineScope")
            .Field("TotalLabel", WireType.Text)
            .Field("ErrorMessage", WireType.Message)
            .Field("Buying", WireType.Boolean)
            .Action("OnBuy", code: 1)
            .Action("OnContinue", code: 2);

        model.Value("ReceiptLine", home + ".Receipt")
            .Field("Description", WireType.Text)
            .Field("Quantity", WireType.Int32)
            .Field("ValueLabel", WireType.Text);

        model.Scope("ReceiptScope", vid: "e8d0bd8ae3bc", home + ".Receipt")
            .Field("NotifySuccess", WireType.Boolean)
            .Field("DateLabel", WireType.Message)
            .Field("Lines", WireType.ListOf(WireType.Value("ReceiptLine")))
            .Field("TotalLabel", WireType.Text)
            .Field("Corrections", WireType.ListOf(WireType.Message))
            .Action("OnContinue", code: 1);
    }

    private static void Admin(ScopeModel model)
    {
        const string admin = Scopes + ".Home.Admin";

        model.Value("AdminPurchaseRow", admin)
            .Field("Id", WireType.Int64)
            .Field("NumberLabel", WireType.Message)
            .Field("CustomerLabel", WireType.Text)
            .Field("DateLabel", WireType.Message)
            .Field("ItemsLabel", WireType.Text)
            .Field("TotalLabel", WireType.Text)
            .Field("Corrected", WireType.Boolean);

        model.Scope("AdminScope", vid: "9a6e1c4b2d01", admin)
            .View("Content")
            .Field("CustomerFilter", WireType.Text)
            .Field("Purchases", WireType.ListOf(WireType.Value("AdminPurchaseRow")))
            .Field("Loading", WireType.Boolean)
            .Field("CountLabel", WireType.Message)
            .Field("PageLabel", WireType.Message)
            .Field("HasPrevious", WireType.Boolean)
            .Field("HasNext", WireType.Boolean)
            .Action("OnFilter", code: 1, Param.Text("p.filter"))
            .Action("OnPrevious", code: 2)
            .Action("OnNext", code: 3)
            .Action("OnOpenPurchase", code: 4, Param.Int64("p.purchaseId"))
            .Action("OnBack", code: 5);

        model.Value("AmendmentEntry", admin + ".Amend")
            .Field("DateLabel", WireType.Message)
            .Field("AuthorLabel", WireType.Text)
            .Field("Reason", WireType.Text)
            .Field("Changes", WireType.ListOf(WireType.Message));

        model.Scope("AmendLineScope", vid: "9a6e1c4b2d03", admin + ".Amend")
            .Field("ItemId", WireType.Int64)
            .Field("Name", WireType.Text)
            .Field("PriceLabel", WireType.Text)
            .Field("Quantity", WireType.Int32)
            .Field("NewQuantity", WireType.Int32)
            .Action("OnChangeNewQuantity", code: 1, Param.Int32("p.quantity"));

        model.Scope("AmendScope", vid: "9a6e1c4b2d02", admin + ".Amend")
            .Field("TitleLabel", WireType.Message)
            .Field("CustomerLabel", WireType.Text)
            .Field("DateLabel", WireType.Message)
            .Views("Lines", of: "AmendLineScope")
            .Field("TotalLabel", WireType.Text)
            .Field("NewTotalLabel", WireType.Text)
            .Field("Reason", WireType.Text)
            .Field("History", WireType.ListOf(WireType.Value("AmendmentEntry")))
            .Field("CanConfirm", WireType.Boolean)
            .Field("Saving", WireType.Boolean)
            .Field("ErrorMessage", WireType.Message)
            .Field("SuccessMessage", WireType.Message)
            .Action("OnChangeReason", code: 1, Param.Text("p.reason"))
            .Action("OnConfirm", code: 2)
            .Action("OnBack", code: 3);
    }
}
