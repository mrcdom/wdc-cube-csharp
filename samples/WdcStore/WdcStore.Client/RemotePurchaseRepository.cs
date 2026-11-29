using Wdc.Rest.Client;
using WdcStore.Domain.Purchases;

namespace WdcStore.Client;

public sealed class RemotePurchaseRepository(RestClient client)
    : RemoteRepository<Purchase, PurchaseCriteria, long>(client, "/api/repo/purchase", Purchase.Model, () => new PurchaseCriteria()),
        IPurchaseRepository;
