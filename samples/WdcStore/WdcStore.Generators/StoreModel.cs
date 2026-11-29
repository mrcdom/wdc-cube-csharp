using Wdc.Generators;
using static Wdc.Generators.SortColumn;

namespace WdcStore.Generators;

/// <summary>
/// The entities of the store: what generate.cs writes in WdcStore.Domain (entities, criteria, orderings, contracts)
/// and in WdcStore.Persistence (repositories).
/// </summary>
public static class StoreModel
{
    /// <summary>Where the files go, from the folder of the sample.</summary>
    public static CodeLayout Layout(string sample) => new(
        "WdcStore.Generators/StoreModel.cs",
        Path.Combine(sample, "WdcStore.Domain"), "WdcStore.Domain",
        Path.Combine(sample, "WdcStore.Persistence"), "WdcStore.Persistence");

    public static DomainModel Describe()
    {
        var model = new DomainModel();
        Product(model);
        User(model);
        Purchase(model);
        PurchaseItem(model);
        PurchaseAmendment(model);
        PurchaseAmendmentLine(model);
        return model;
    }

    private static void Product(DomainModel model) => model
        .Entity("Product", group: "Products", table: "product", alias: "pr")
        .Summary(GeneratedType.Repository,
            "Products: their table, their criteria, and the image apart (it only comes when asked for).")
        .MappingSummary("How a product is stored; every relation that reaches a product uses it (and its conditions).")
        .Using(GeneratedType.Repository, "Wdc.Domain")
        .Key("Id", FieldType.Int64, generated: true)
        .Field("Name", FieldType.Text)
        .Field("Price", FieldType.Decimal)
        .Field("Description", FieldType.Text, doc: "HTML: a <c>&lt;ul&gt;&lt;li&gt;</c> list, or plain text.")
        .Field("Image", FieldType.Bytes, inDefaultProjection: false, doc: "PNG bytes. Only comes when asked for.")
        .Filter("ProductId", Match.Comparable, on: "Id")
        .Filter("Name", Match.Text)
        .Filter("Price", Match.Comparable)
        .Filter("Description", Match.Text)
        .Ordering("OldestFirst", Asc("Id"))
        .Ordering("NewestFirst", Desc("Id"))
        .Ordering("NameAToZ", Asc("Name"))
        .Ordering("CheapestFirst", Asc("Price"))
        .Ordering("MostExpensiveFirst", Desc("Price"));

    private static void User(DomainModel model) => model
        .Entity("User", group: "Users", table: "user_account", alias: "us")
        .Summary(GeneratedType.Repository,
            "Users: their table and their criteria. The password is a column, never a criterion.")
        .MappingSummary("How a user is stored; every relation that reaches a user uses it (and its conditions).")
        .Key("Id", FieldType.Int64, generated: true)
        .Field("UserName", FieldType.Text, doc: "The login.")
        .Field("Password", FieldType.Text, inDefaultProjection: false,
            doc: "The password hash (<see cref=\"PasswordHash\"/>). Never in the default projection.")
        .Field("Name", FieldType.Text, doc: "The display name.")
        .Field("Roles", FieldType.Text, doc: "Comma-separated <see cref=\"Role\"/> names.")
        .Filter("UserId", Match.Comparable, on: "Id")
        .Filter("UserName", Match.Text, doc: "The login. The password is deliberately not a criterion.")
        .Filter("Name", Match.Text)
        .Filter("Roles", Match.Text)
        .Ordering("OldestFirst", Asc("Id"))
        .Ordering("NewestFirst", Desc("Id"))
        .Ordering("NameAToZ", Asc("Name"))
        .Ordering("LoginAToZ", Asc("UserName"));

    private static void Purchase(DomainModel model) => model
        .Entity("Purchase", group: "Purchases", table: "purchase", alias: "pu")
        .Summary(GeneratedType.Contract, "Purchases. An insert writes the purchase and its items together.")
        .Summary(GeneratedType.Repository,

            "A purchase is written with its items in one transaction, by the framework's cascade: its items belong to " +

            "it — they are inserted with it, synchronised on update when the projection marks them, and deleted with it.")
        .MappingSummary(

            "How a purchase is stored. Its relations point at the other repositories' mappings, so a criteria carried " +

            "by the projection of <c>items</c> is translated by <see cref=\"PurchaseItemRepository\"/>'s own conditions.")
        .Using(GeneratedType.Repository, "Wdc.Domain")
        .Key("Id", FieldType.Int64, generated: true)
        .Field("BuyDate", FieldType.Instant)
        .Reference("User", to: "User", column: "user_id")
        .Collection("Items", of: "PurchaseItem", column: "purchase_id", cascadeDelete: true)
        .Collection("Amendments", of: "PurchaseAmendment", column: "purchase_id", cascadeDelete: true,
            doc: "The errata of the purchase, written only by inserting them.")
        .Filter("PurchaseId", Match.Comparable, on: "Id")
        .Filter("UserId", Match.Equality, on: "User")
        .Filter("BuyDate", Match.Comparable)
        .CustomFilter("ProductId", Match.Equality, FieldType.Int64,
            doc: "Purchases that contain the product (a field of the items, not of the purchase).")
        .CustomFilter("CustomerName", Match.Text, FieldType.Text,
            doc: "Purchases of users whose name matches (a field of the user, not of the purchase).")
        .Ordering("OldestFirst", Asc("Id"))
        .Ordering("NewestFirst", Desc("Id"))
        .Ordering("MostRecentPurchaseFirst", Desc("BuyDate"), Desc("Id"))
        .Ordering("EarliestPurchaseFirst", Asc("BuyDate"));

    private static void PurchaseItem(DomainModel model) => model
        .Entity("PurchaseItem", group: "Purchases", table: "purchase_item", alias: "pi")
        .Summary(GeneratedType.Repository,
            "The items of the purchases: their table and their criteria; written alone or with their purchase.")
        .MappingSummary(

            "How an item is stored; its relations point at the purchase's and the product's mappings, and a purchase's " +
            "<c>items</c> are filtered here, by <see cref=\"Conditions\"/>.")
        .Using(GeneratedType.Repository, "Wdc.Domain")
        .Key("Id", FieldType.Int64, generated: true)
        .Field("Amount", FieldType.Int32)
        .Field("Price", FieldType.Decimal, doc: "The unit price when bought.")
        .Reference("Purchase", to: "Purchase", column: "purchase_id")
        .Reference("Product", to: "Product", column: "product_id")
        .Filter("PurchaseItemId", Match.Comparable, on: "Id")
        .Filter("PurchaseId", Match.Equality, on: "Purchase")
        .Filter("ProductId", Match.Equality, on: "Product")
        .CustomFilter("UserId", Match.Equality, FieldType.Int64,
            doc: "Items of the purchases of this user (virtual: through the purchase).")
        .Filter("Amount", Match.Comparable)
        .Filter("Price", Match.Comparable)
        .Ordering("OldestFirst", Asc("Id"))
        .Ordering("NewestFirst", Desc("Id"))
        .Ordering("MostExpensiveFirst", Desc("Price"))
        .Ordering("LargestQuantityFirst", Desc("Amount"));

    private static void PurchaseAmendment(DomainModel model) => model
        .Entity("PurchaseAmendment", group: "Purchases", table: "purchase_amendment", alias: "pa")
        .Summary(GeneratedType.Entity,
            "An errata of a purchase already made: who corrected it, when, why, and what each item went from and to. " +
            "Inserting it is what applies the correction to the purchase's items; once inserted it does not change.")
        .Summary(GeneratedType.Repository,
            "The errata of the purchases: inserted with their lines, deleted with their purchase.")
        .Key("Id", FieldType.Int64, generated: true)
        .Field("Date", FieldType.Instant, column: "amend_date",
            doc: "When the correction was made (set by whoever applies it, not by the request).")
        .Field("Reason", FieldType.Text, doc: "Why: required.")
        .Reference("Purchase", to: "Purchase", column: "purchase_id")
        .Reference("Author", to: "User", column: "author_id",
            doc: "Who corrected it (set by whoever applies it: the actor).")
        .Collection("Lines", of: "PurchaseAmendmentLine", column: "amendment_id", cascadeDelete: true)
        .Filter("PurchaseAmendmentId", Match.Comparable, on: "Id")
        .Filter("PurchaseId", Match.Equality, on: "Purchase")
        .Filter("AuthorId", Match.Equality, on: "Author")
        .CustomFilter("UserId", Match.Equality, FieldType.Int64,
            doc: "Errata of the purchases of this user (virtual: through the purchase).")
        .Filter("Date", Match.Comparable)
        .Ordering("OldestFirst", Asc("Id"))
        .Ordering("NewestFirst", Desc("Id"));

    private static void PurchaseAmendmentLine(DomainModel model) => model
        .Entity("PurchaseAmendmentLine", group: "Purchases", table: "purchase_amendment_line", alias: "pl")
        .Summary(GeneratedType.Entity,

            "One item corrected by an errata: the amount it had and the one it has now (0: removed). The item is kept " +
            "by its key only, since a removed item no longer exists; the product and the price say what it was.")
        .Summary(GeneratedType.Repository, "The lines of the errata: written only with their errata.")
        .Key("Id", FieldType.Int64, generated: true)
        .Field("ItemId", FieldType.Int64, doc: "The item corrected (of the amendment's purchase).")
        .Field("Price", FieldType.Decimal, doc: "The unit price of the item, as bought (filled in from the item).")
        .Field("AmountBefore", FieldType.Int32,
            doc: "The amount before the correction (filled in from the item; if sent, it must match it).")
        .Field("AmountAfter", FieldType.Int32, doc: "The amount after it: smaller than before; 0 removes the item.")
        .Reference("Amendment", to: "PurchaseAmendment", column: "amendment_id")
        .Reference("Product", to: "Product", column: "product_id", doc: "The item's product (filled in from the item).")
        .Filter("PurchaseAmendmentLineId", Match.Comparable, on: "Id")
        .Filter("PurchaseAmendmentId", Match.Equality, on: "Amendment")
        .Filter("ItemId", Match.Equality)
        .CustomFilter("UserId", Match.Equality, FieldType.Int64,
            doc: "Lines of errata of the purchases of this user (virtual: through the errata and its purchase).")
        .Ordering("OldestFirst", Asc("Id"))
        .Ordering("NewestFirst", Desc("Id"));
}
