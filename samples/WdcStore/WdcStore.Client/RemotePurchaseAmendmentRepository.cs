using Wdc.Rest.Client;
using WdcStore.Domain.Purchases;

namespace WdcStore.Client;

public sealed class RemotePurchaseAmendmentRepository(RestClient client)
    : RemoteRepository<PurchaseAmendment, PurchaseAmendmentCriteria, long>(client, "/api/repo/purchase-amendment",
        PurchaseAmendment.Model, () => new PurchaseAmendmentCriteria()), IPurchaseAmendmentRepository;
