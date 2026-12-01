// Generated from WdcStore.Generators/Metadata/entities/PurchaseAmendment.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Persistence;
using WdcStore.Domain.Purchases;

namespace WdcStore.Persistence;

/// <summary>The errata of the purchases: inserted with their lines, deleted with their purchase.</summary>
public sealed class PurchaseAmendmentRepository(Database database)
    : SqlRepository<PurchaseAmendment, PurchaseAmendmentCriteria, long>(database, Mapping), IPurchaseAmendmentRepository
{
    public static readonly EntityMapping<PurchaseAmendment> Mapping =
        EntityMapping.For(PurchaseAmendment.Model, "purchase_amendment", "pa")
            .Key("id", generated: true)
            .Column("date", "amend_date")
            .Column("reason")
            .Reference("purchase", "purchase_id", () => PurchaseRepository.Mapping)
            .Reference("author", "author_id", () => UserRepository.Mapping)
            .Collection("lines", "amendment_id", () => PurchaseAmendmentLineRepository.Mapping, cascadeDelete: true)
            .Conditions<PurchaseAmendmentCriteria>(Conditions)
            .Ordering<PurchaseAmendmentOrderBy>(order => order switch
            {
                PurchaseAmendmentOrderBy.NewestFirst => [SortSpec.Desc("id")],
                _ => [SortSpec.Asc("id")], // OldestFirst
            })
            .Build();

    /// <summary>The criteria of PurchaseAmendment as SQL conditions on its table.</summary>
    private static ISqlFragment? Conditions(PurchaseAmendmentCriteria criteria, FilterContext context) => Sql.And([
        context.Translate("id", criteria.PurchaseAmendmentId),
        context.Translate("purchase_id", criteria.PurchaseId),
        context.Translate("author_id", criteria.AuthorId),
        UserIdCondition(criteria, context), // not a column: written in the custom area
        context.Translate("amend_date", criteria.Date),
        context.AnyOf(criteria.AnyOf, group => Conditions(group, context)),
    ]);

    // <custom-code>
    /// <summary>
    /// An errata is written whole — its own fields and its lines, whatever projection came — so its record never
    /// lacks what it corrected.
    /// </summary>
    public override Task<bool> Insert(PurchaseAmendment bean, PurchaseAmendment? projection = null,
        CancellationToken cancellationToken = default) =>
        base.Insert(bean, null, cancellationToken);

    /// <summary>Errata whose purchases belong to the user asked for (the user owns the purchase).</summary>
    private static ISqlFragment? UserIdCondition(PurchaseAmendmentCriteria criteria, FilterContext context)
    {
        if (!FilterContext.Asks(criteria.UserId))
        {
            return null;
        }

        var purchase = context.NewAlias("pu");
        var onUser = context.Translate(Sql.Column(purchase, "user_id"), criteria.UserId);
        return Sql.Exists(w =>
        {
            w.Append("SELECT 1 FROM ").Table("purchase").Append(' ').Identifier(purchase).Append(" WHERE ");
            Sql.And([Sql.Equal(Sql.Column(purchase, "id"), context.Column("purchase_id")), onUser])!.Render(w);
        });
    }
    // </custom-code>
}
