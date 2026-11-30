using Wdc.Domain;
using WdcStore.Domain;
using WdcStore.Domain.Purchases;
using WdcStore.Scopes;
using WdcStore.Scopes.Home;
using WdcStore.Scopes.Home.Admin;
using WdcStore.Scopes.Home.Admin.Amend;

namespace WdcStore.Presentation.Modules.Home.Admin.Amend.Calls;

/// <summary>Records a correction of a purchase, with its lines, in one transaction.</summary>
/// <returns>Whether it was recorded.</returns>
/// <exception cref="InvalidRequestException">A line's quantity before differs from the stored one.</exception>
public sealed class AmendmentCreate(StoreRepositories repositories, PurchaseAmendment errata)
    : ResourceCreate<bool>(repositories.Transactions)
{
    protected override Task<bool> Create(CancellationToken cancellationToken) =>
        repositories.Amendments.Insert(errata, cancellationToken: cancellationToken);
}
