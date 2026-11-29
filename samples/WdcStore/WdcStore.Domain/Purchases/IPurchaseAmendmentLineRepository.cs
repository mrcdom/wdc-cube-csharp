using Wdc.Domain;

namespace WdcStore.Domain.Purchases;

public interface IPurchaseAmendmentLineRepository : IRepository<PurchaseAmendmentLine, PurchaseAmendmentLineCriteria, long>;
