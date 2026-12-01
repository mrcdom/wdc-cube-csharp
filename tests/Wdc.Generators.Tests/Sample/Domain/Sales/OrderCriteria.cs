// Generated from Metadata/entities/Order.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Domain;

namespace Wdc.Generators.Tests.Sample.Domain.Sales;

public sealed class OrderCriteria : Criteria<OrderCriteria, Order, OrderOrderBy>
{
    public OrderCriteria()
    {
        CustomerCode = Equality(ValueKinds.String, "customerCode");
        Total = Comparable(ValueKinds.Decimal, "total");
        CustomerName = Text("customerName");
    }

    public Criterion<OrderCriteria, string?> CustomerCode { get; }

    public ComparableCriterion<OrderCriteria, decimal?> Total { get; }

    public TextCriterion<OrderCriteria> CustomerName { get; }

    // <custom-code>
    // </custom-code>
}
