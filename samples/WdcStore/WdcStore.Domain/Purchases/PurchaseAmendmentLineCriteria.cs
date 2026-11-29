using Wdc.Domain;

namespace WdcStore.Domain.Purchases;

public sealed partial class PurchaseAmendmentLineCriteria
    : Criteria<PurchaseAmendmentLineCriteria, PurchaseAmendmentLine, PurchaseAmendmentLineOrderBy>
{
    public partial ComparableCriterion<PurchaseAmendmentLineCriteria, long?> PurchaseAmendmentLineId { get; }

    public partial Criterion<PurchaseAmendmentLineCriteria, long?> PurchaseAmendmentId { get; }

    public partial Criterion<PurchaseAmendmentLineCriteria, long?> ItemId { get; }

    /// <summary>Lines of errata of the purchases of this user (virtual: through the errata and its purchase).</summary>
    public partial Criterion<PurchaseAmendmentLineCriteria, long?> UserId { get; }
}
