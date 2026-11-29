using Wdc.Rest.Client;
using WdcStore.Domain.Purchases;

namespace WdcStore.Client;

public sealed class RemotePurchaseAmendmentLineRepository(RestClient client)
    : RemoteRepository<PurchaseAmendmentLine, PurchaseAmendmentLineCriteria, long>(client, "/api/repo/purchase-amendment-line",
        PurchaseAmendmentLine.Model, () => new PurchaseAmendmentLineCriteria()), IPurchaseAmendmentLineRepository;
