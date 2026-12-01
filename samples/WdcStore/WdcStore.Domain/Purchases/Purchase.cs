// Generated from WdcStore.Generators/Metadata/entities/Purchase.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Domain;
using WdcStore.Domain.Users;

namespace WdcStore.Domain.Purchases;

public sealed class Purchase : IKeyedEntity
{
    public static readonly EntityModel<Purchase> Model = EntityModel.For(() => new Purchase())
        .Key(ValueKinds.Int64, "id", p => p.Id, (p, value) => p.Id = value)
        .Field(ValueKinds.Instant, "buyDate", p => p.BuyDate, (p, value) => p.BuyDate = value)
        .Reference("user", p => p.User, (p, value) => p.User = value, () => User.Model)
        .Collection("items", p => p.Items, (p, value) => p.Items = value,
            () => PurchaseItem.Model, () => new PurchaseItemCriteria())
        .Collection("amendments", p => p.Amendments, (p, value) => p.Amendments = value,
            () => PurchaseAmendment.Model, () => new PurchaseAmendmentCriteria())
        .Build();

    public long? Id { get; set; }

    public DateTimeOffset? BuyDate { get; set; }

    public User? User { get; set; }

    public List<PurchaseItem>? Items { get; set; }

    /// <summary>The errata of the purchase, written only by inserting them.</summary>
    public List<PurchaseAmendment>? Amendments { get; set; }

    object? IKeyedEntity.Key => Id;

    // <custom-code>
    // </custom-code>
}
