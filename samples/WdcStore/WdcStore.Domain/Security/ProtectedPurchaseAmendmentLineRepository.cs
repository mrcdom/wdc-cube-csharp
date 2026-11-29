using Wdc.Domain;
using WdcStore.Domain.Purchases;

namespace WdcStore.Domain.Security;

/// <summary>The errata line repository as an actor sees it: through <see cref="PurchaseAmendmentLinePolicy"/>.</summary>
public sealed class ProtectedPurchaseAmendmentLineRepository(IPurchaseAmendmentLineRepository inner,
    DataPolicy<PurchaseAmendmentLine, PurchaseAmendmentLineCriteria> policy, Protection protection)
    : ProtectedRepository<PurchaseAmendmentLine, PurchaseAmendmentLineCriteria, long>(inner, policy,
        (c, id) => c.PurchaseAmendmentLineId.Restrict(id), protection), IPurchaseAmendmentLineRepository;
