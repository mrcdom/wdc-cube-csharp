using Wdc.Rest.Client;
using WdcStore.Domain.Purchases;

namespace WdcStore.Client;

public sealed class RemotePurchaseItemRepository(RestClient client)
    : RemoteRepository<PurchaseItem, PurchaseItemCriteria, long>(client, "/api/repo/purchase-item", PurchaseItem.Model,
        () => new PurchaseItemCriteria()), IPurchaseItemRepository;
