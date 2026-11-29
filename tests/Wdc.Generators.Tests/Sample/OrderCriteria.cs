using Wdc.Domain;

namespace Wdc.Generators.Tests.Sample;

public sealed partial class OrderCriteria : Criteria<OrderCriteria, Order, OrderOrderBy>
{
    public partial ComparableCriterion<OrderCriteria, long?> OrderId { get; }

    public partial ComparableCriterion<OrderCriteria, DateTimeOffset?> BuyDate { get; }

    public partial Criterion<OrderCriteria, Color?> Color { get; }

    public partial Criterion<OrderCriteria, long?> CustomerId { get; }

    public partial TextCriterion<OrderCriteria> CustomerName { get; }

    public partial TextCriterion<OrderCriteria> Remark { get; }
}
