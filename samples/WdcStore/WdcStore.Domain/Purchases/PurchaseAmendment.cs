// Generated from WdcStore.Generators/Metadata/entities/PurchaseAmendment.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Domain;
using WdcStore.Domain.Users;

namespace WdcStore.Domain.Purchases;

/// <summary>
/// An errata of a purchase already made: who corrected it, when, why, and what each item went from and to. Inserting it
/// is what applies the correction to the purchase's items; once inserted it does not change.
/// </summary>
public sealed class PurchaseAmendment : IKeyedEntity
{
    public static readonly EntityModel<PurchaseAmendment> Model = EntityModel.For(() => new PurchaseAmendment())
        .Key(ValueKinds.Int64, "id", a => a.Id, (a, value) => a.Id = value)
        .Field(ValueKinds.Instant, "date", a => a.Date, (a, value) => a.Date = value)
        .Field(ValueKinds.String, "reason", a => a.Reason, (a, value) => a.Reason = value)
        .Reference("purchase", a => a.Purchase, (a, value) => a.Purchase = value, () => Purchase.Model)
        .Reference("author", a => a.Author, (a, value) => a.Author = value, () => User.Model)
        .Collection("lines", a => a.Lines, (a, value) => a.Lines = value,
            () => PurchaseAmendmentLine.Model, () => new PurchaseAmendmentLineCriteria())
        .Build();

    public long? Id { get; set; }

    /// <summary>When the correction was made (set by whoever applies it, not by the request).</summary>
    public DateTimeOffset? Date { get; set; }

    /// <summary>Why: required.</summary>
    public string? Reason { get; set; }

    public Purchase? Purchase { get; set; }

    /// <summary>Who corrected it (set by whoever applies it: the actor).</summary>
    public User? Author { get; set; }

    public List<PurchaseAmendmentLine>? Lines { get; set; }

    object? IKeyedEntity.Key => Id;

    // <custom-code>
    // </custom-code>
}
