// Generated from Metadata/entities/OrderLine.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Domain;

namespace Wdc.Generators.Tests.Sample.Domain.Sales;

public sealed class OrderLine : IKeyedEntity
{
    public static readonly EntityModel<OrderLine> Model = EntityModel.For(() => new OrderLine())
        .Key(ValueKinds.Int32, "id", l => l.Id, (l, value) => l.Id = value)
        .Field(ValueKinds.Int32, "quantity", l => l.Quantity, (l, value) => l.Quantity = value)
        .Reference("order", l => l.Order, (l, value) => l.Order = value, () => Order.Model)
        .Build();

    public int? Id { get; set; }

    public int? Quantity { get; set; }

    public Order? Order { get; set; }

    object? IKeyedEntity.Key => Id;

    // <custom-code>
    // </custom-code>
}
