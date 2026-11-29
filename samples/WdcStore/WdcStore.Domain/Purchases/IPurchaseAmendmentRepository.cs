using Wdc.Domain;

namespace WdcStore.Domain.Purchases;

public interface IPurchaseAmendmentRepository : IRepository<PurchaseAmendment, PurchaseAmendmentCriteria, long>;
