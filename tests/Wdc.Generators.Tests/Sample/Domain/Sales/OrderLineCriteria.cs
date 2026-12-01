// Generated from Metadata/entities/OrderLine.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Domain;

namespace Wdc.Generators.Tests.Sample.Domain.Sales;

public sealed class OrderLineCriteria : Criteria<OrderLineCriteria, OrderLine, OrderLineOrderBy>
{
    public OrderLineCriteria()
    {
        OrderId = Equality(ValueKinds.Int64, "orderId");
    }

    public Criterion<OrderLineCriteria, long?> OrderId { get; }

    // <custom-code>
    // </custom-code>
}
