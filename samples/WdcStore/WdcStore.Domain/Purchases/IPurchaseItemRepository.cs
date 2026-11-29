using Wdc.Domain;

namespace WdcStore.Domain.Purchases;

public interface IPurchaseItemRepository : IRepository<PurchaseItem, PurchaseItemCriteria, long>;
