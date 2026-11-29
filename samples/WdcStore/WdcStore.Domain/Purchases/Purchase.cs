using Wdc.Generators;
using WdcStore.Domain.Users;

namespace WdcStore.Domain.Purchases;

[Entity]
public sealed partial class Purchase
{
    public long? Id { get; set; }

    public DateTimeOffset? BuyDate { get; set; }

    public User? User { get; set; }

    public List<PurchaseItem>? Items { get; set; }

    /// <summary>The errata of the purchase, written only by inserting them.</summary>
    public List<PurchaseAmendment>? Amendments { get; set; }
}
