using Wdc.Domain;

namespace WdcStore.Domain.Purchases;

public sealed partial class PurchaseAmendmentCriteria : Criteria<PurchaseAmendmentCriteria, PurchaseAmendment, PurchaseAmendmentOrderBy>
{
    public partial ComparableCriterion<PurchaseAmendmentCriteria, long?> PurchaseAmendmentId { get; }

    public partial Criterion<PurchaseAmendmentCriteria, long?> PurchaseId { get; }

    public partial Criterion<PurchaseAmendmentCriteria, long?> AuthorId { get; }

    /// <summary>Errata of the purchases of this user (virtual: through the purchase).</summary>
    public partial Criterion<PurchaseAmendmentCriteria, long?> UserId { get; }

    public partial ComparableCriterion<PurchaseAmendmentCriteria, DateTimeOffset?> Date { get; }
}
