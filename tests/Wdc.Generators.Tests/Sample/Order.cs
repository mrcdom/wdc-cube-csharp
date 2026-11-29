namespace Wdc.Generators.Tests.Sample;

[Entity]
public sealed partial class Order
{
    public long? Id { get; set; }

    public DateTimeOffset? BuyDate { get; set; }

    public Color? Color { get; set; }

    public byte[]? Receipt { get; set; }

    public string? Note
    {
        get;
        set => field = value?.Trim();
    }

    public Customer? Customer { get; set; }

    public List<OrderLine>? Lines { get; set; }

    // Shortcuts to the referenced key: not fields.
    public long? CustomerCode => Customer?.Code;

    public long? CustomerKey
    {
        get => Customer?.Code;
        set => Customer = value is null ? null : new Customer { Code = value };
    }
}
