// Generated from WdcStore.Generators/Metadata/entities/Purchase.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Domain;
using Wdc.Persistence;
using WdcStore.Domain.Purchases;

namespace WdcStore.Persistence;

/// <summary>
/// A purchase is written with its items in one transaction, by the framework's cascade: its items belong to it — they
/// are inserted with it, synchronised on update when the projection marks them, and deleted with it.
/// </summary>
public sealed class PurchaseRepository(Database database)
    : SqlRepository<Purchase, PurchaseCriteria, long>(database, Mapping), IPurchaseRepository
{
    /// <summary>
    /// How a purchase is stored. Its relations point at the other repositories' mappings, so a criteria carried by the
    /// projection of <c>items</c> is translated by <see cref="PurchaseItemRepository"/>'s own conditions.
    /// </summary>
    public static readonly EntityMapping<Purchase> Mapping = EntityMapping.For(Purchase.Model, "purchase", "pu")
        .Key("id", generated: true)
        .Column("buyDate", "buy_date")
        .Reference("user", "user_id", () => UserRepository.Mapping)
        .Collection("items", "purchase_id", () => PurchaseItemRepository.Mapping, cascadeDelete: true)
        .Collection("amendments", "purchase_id", () => PurchaseAmendmentRepository.Mapping, cascadeDelete: true)
        .Conditions<PurchaseCriteria>(Conditions)
        .Ordering<PurchaseOrderBy>(order => order switch
        {
            PurchaseOrderBy.NewestFirst => [SortSpec.Desc("id")],
            PurchaseOrderBy.MostRecentPurchaseFirst => [SortSpec.Desc("buy_date"), SortSpec.Desc("id")],
            PurchaseOrderBy.EarliestPurchaseFirst => [SortSpec.Asc("buy_date")],
            _ => [SortSpec.Asc("id")], // OldestFirst
        })
        .Build();

    /// <summary>The criteria of Purchase as SQL conditions on its table.</summary>
    private static ISqlFragment? Conditions(PurchaseCriteria criteria, FilterContext context) => Sql.And([
        context.Translate("id", criteria.PurchaseId),
        context.Translate("user_id", criteria.UserId),
        context.Translate("buy_date", criteria.BuyDate),
        ProductIdCondition(criteria, context), // not a column: written in the custom area
        CustomerNameCondition(criteria, context), // not a column: written in the custom area
        context.AnyOf(criteria.AnyOf, group => Conditions(group, context)),
    ]);

    // <custom-code>
    /// <summary>A purchase is made when it is created (the cart is not stored): it comes with its date.</summary>
    public override Task<bool> Insert(Purchase bean, Purchase? projection = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(bean);
        if (bean.BuyDate is null)
        {
            throw new InvalidRequestException("a purchase needs its date of purchase");
        }

        return base.Insert(bean, projection, cancellationToken);
    }

    /// <summary>
    /// Purchases that contain the product asked for. The product is not a column of the purchase but of its items:
    /// the criterion is a field like the others; only where the condition applies changes.
    /// </summary>
    private static ISqlFragment? ProductIdCondition(PurchaseCriteria criteria, FilterContext context)
    {
        if (!FilterContext.Asks(criteria.ProductId))
        {
            return null;
        }

        var item = context.NewAlias("pi");
        var onProduct = context.Translate(Sql.Column(item, "product_id"), criteria.ProductId);
        return Sql.Exists(w =>
        {
            w.Append("SELECT 1 FROM ").Table("purchase_item").Append(' ').Identifier(item).Append(" WHERE ");
            Sql.And([Sql.Equal(Sql.Column(item, "purchase_id"), context.Column("id")), onProduct])!.Render(w);
        });
    }

    /// <summary>Purchases of users whose name matches: the name is a field of the user, correlated by the foreign key.</summary>
    private static ISqlFragment? CustomerNameCondition(PurchaseCriteria criteria, FilterContext context)
    {
        if (!FilterContext.Asks(criteria.CustomerName))
        {
            return null;
        }

        var user = context.NewAlias("us");
        var onName = context.Translate(Sql.Column(user, "name"), criteria.CustomerName);
        return Sql.Exists(w =>
        {
            w.Append("SELECT 1 FROM ").Table("user_account").Append(' ').Identifier(user).Append(" WHERE ");
            Sql.And([Sql.Equal(Sql.Column(user, "id"), context.Column("user_id")), onName])!.Render(w);
        });
    }
    // </custom-code>
}
