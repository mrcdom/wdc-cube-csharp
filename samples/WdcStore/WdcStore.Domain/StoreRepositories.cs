using Wdc.Domain;
using WdcStore.Domain.Products;
using WdcStore.Domain.Purchases;
using WdcStore.Domain.Users;

namespace WdcStore.Domain;

/// <summary>The repositories and the transaction service, as one thing the presentation receives.</summary>
public sealed record StoreRepositories(
    IUserRepository Users,
    IProductRepository Products,
    IPurchaseRepository Purchases,
    IPurchaseItemRepository PurchaseItems,
    IPurchaseAmendmentRepository Amendments,
    IPurchaseAmendmentLineRepository AmendmentLines,
    ITransactionService Transactions);
