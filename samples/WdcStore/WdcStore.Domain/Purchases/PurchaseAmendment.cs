using Wdc.Generators;
using WdcStore.Domain.Users;

namespace WdcStore.Domain.Purchases;

/// <summary>
/// An errata of a purchase already made: who corrected it, when, why, and what each item went from
/// and to. Inserting it is what applies the correction to the purchase's items; once inserted it does not change.
/// </summary>
[Entity]
public sealed partial class PurchaseAmendment
{
    public long? Id { get; set; }

    /// <summary>When the correction was made (set by whoever applies it, not by the request).</summary>
    public DateTimeOffset? Date { get; set; }

    /// <summary>Why: required.</summary>
    public string? Reason { get; set; }

    public Purchase? Purchase { get; set; }

    /// <summary>Who corrected it (set by whoever applies it: the actor).</summary>
    public User? Author { get; set; }

    public List<PurchaseAmendmentLine>? Lines { get; set; }
}
