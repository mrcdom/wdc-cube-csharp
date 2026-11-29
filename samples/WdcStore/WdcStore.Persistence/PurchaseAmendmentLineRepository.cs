using Wdc.Domain;
using Wdc.Generators;
using Wdc.Persistence;
using WdcStore.Domain.Purchases;

namespace WdcStore.Persistence;

/// <summary>The lines of the errata: written only with their errata.</summary>
[SqlTable(typeof(PurchaseAmendmentLine), "purchase_amendment_line", "pl", GeneratedKey = true)]
[Criterion(nameof(PurchaseAmendmentLineCriteria.PurchaseAmendmentId), "amendment_id")]
[Reference(nameof(PurchaseAmendmentLine.Amendment), "amendment_id")]
[Reference(nameof(PurchaseAmendmentLine.Product), "product_id")]
public sealed partial class PurchaseAmendmentLineRepository(Database database)
    : SqlRepository<PurchaseAmendmentLine, PurchaseAmendmentLineCriteria, long>(database, Mapping), IPurchaseAmendmentLineRepository
{
    private static partial IReadOnlyList<SortSpec> Sorting(PurchaseAmendmentLineOrderBy order) => order switch
    {
        PurchaseAmendmentLineOrderBy.NewestFirst => [SortSpec.Desc("id")],
        _ => [SortSpec.Asc("id")],
    };

    /// <summary>Lines whose errata are of purchases of the user asked for: through the errata, then the purchase.</summary>
    private static partial ISqlFragment? UserIdCondition(PurchaseAmendmentLineCriteria criteria, FilterContext t)
    {
        if (!FilterContext.Asks(criteria.UserId))
        {
            return null;
        }

        var amendment = t.NewAlias("pa");
        var purchase = t.NewAlias("pu");
        var onUser = t.Translate(Sql.Column(purchase, "user_id"), criteria.UserId);
        return Sql.Exists(w =>
        {
            w.Append("SELECT 1 FROM ").Table("purchase_amendment").Append(' ').Identifier(amendment)
                .Append(" JOIN ").Table("purchase").Append(' ').Identifier(purchase).Append(" ON ");
            Sql.Equal(Sql.Column(purchase, "id"), Sql.Column(amendment, "purchase_id")).Render(w);
            w.Append(" WHERE ");
            Sql.And([Sql.Equal(Sql.Column(amendment, "id"), t.Column("amendment_id")), onUser])!.Render(w);
        });
    }
}
