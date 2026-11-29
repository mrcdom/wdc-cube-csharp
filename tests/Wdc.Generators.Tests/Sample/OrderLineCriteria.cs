using Wdc.Domain;

namespace Wdc.Generators.Tests.Sample;

public sealed partial class OrderLineCriteria : Criteria<OrderLineCriteria, OrderLine>
{
    public partial Criterion<OrderLineCriteria, long?> OrderId { get; }
}
