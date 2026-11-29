namespace Wdc.Generators.Tests.Sample;

[Entity]
public sealed partial class OrderLine
{
    public long? Id { get; set; }

    public int? Amount { get; set; }

    public Order? Order { get; set; }
}
