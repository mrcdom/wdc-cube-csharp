// Generated from WdcStore.Generators/Metadata/entities/PurchaseAmendmentLine.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Persistence;
using WdcStore.Domain.Purchases;

namespace WdcStore.Persistence;

/// <summary>The lines of the errata: written only with their errata.</summary>
public sealed class PurchaseAmendmentLineRepository(Database database)
    : SqlRepository<PurchaseAmendmentLine, PurchaseAmendmentLineCriteria, long>(database, Mapping), IPurchaseAmendmentLineRepository
{
    public static readonly EntityMapping<PurchaseAmendmentLine> Mapping =
        EntityMapping.For(PurchaseAmendmentLine.Model, "purchase_amendment_line", "pl")
            .Key("id", generated: true)
            .Column("itemId", "item_id")
            .Column("price")
            .Column("amountBefore", "amount_before")
            .Column("amountAfter", "amount_after")
            .Reference("amendment", "amendment_id", () => PurchaseAmendmentRepository.Mapping)
            .Reference("product", "product_id", () => ProductRepository.Mapping)
            .Conditions<PurchaseAmendmentLineCriteria>(Conditions)
            .Ordering<PurchaseAmendmentLineOrderBy>(order => order switch
            {
                PurchaseAmendmentLineOrderBy.NewestFirst => [SortSpec.Desc("id")],
                _ => [SortSpec.Asc("id")], // OldestFirst
            })
            .Build();

    /// <summary>The criteria of PurchaseAmendmentLine as SQL conditions on its table.</summary>
    private static ISqlFragment? Conditions(PurchaseAmendmentLineCriteria criteria, FilterContext context) => Sql.And([
        context.Translate("id", criteria.PurchaseAmendmentLineId),
        context.Translate("amendment_id", criteria.PurchaseAmendmentId),
        context.Translate("item_id", criteria.ItemId),
        UserIdCondition(criteria, context), // not a column: written in the custom area
        context.AnyOf(criteria.AnyOf, group => Conditions(group, context)),
    ]);

    // <custom-code>
    /// <summary>Lines whose errata are of purchases of the user asked for: through the errata, then the purchase.</summary>
    private static ISqlFragment? UserIdCondition(PurchaseAmendmentLineCriteria criteria, FilterContext context)
    {
        if (!FilterContext.Asks(criteria.UserId))
        {
            return null;
        }

        var amendment = context.NewAlias("pa");
        var purchase = context.NewAlias("pu");
        var onUser = context.Translate(Sql.Column(purchase, "user_id"), criteria.UserId);
        return Sql.Exists(w =>
        {
            w.Append("SELECT 1 FROM ").Table("purchase_amendment").Append(' ').Identifier(amendment)
                .Append(" JOIN ").Table("purchase").Append(' ').Identifier(purchase).Append(" ON ");
            Sql.Equal(Sql.Column(purchase, "id"), Sql.Column(amendment, "purchase_id")).Render(w);
            w.Append(" WHERE ");
            Sql.And([Sql.Equal(Sql.Column(amendment, "id"), context.Column("amendment_id")), onUser])!.Render(w);
        });
    }
    // </custom-code>
}
