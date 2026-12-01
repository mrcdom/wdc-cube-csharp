// Generated from Metadata/entities/Order.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Domain;

namespace Wdc.Generators.Tests.Sample.Domain.Sales;

public sealed class Order : IKeyedEntity
{
    public static readonly EntityModel<Order> Model = EntityModel.For(() => new Order())
        .Key(ValueKinds.Int64, "id", o => o.Id, (o, value) => o.Id = value)
        .Field(ValueKinds.Instant, "placedAt", o => o.PlacedAt, (o, value) => o.PlacedAt = value)
        .Field(ValueKinds.Decimal, "total", o => o.Total, (o, value) => o.Total = value)
        .Reference("customer", o => o.Customer, (o, value) => o.Customer = value, () => Customer.Model)
        .Collection("lines", o => o.Lines, (o, value) => o.Lines = value,
            () => OrderLine.Model, () => new OrderLineCriteria())
        .Build();

    public long? Id { get; set; }

    public DateTimeOffset? PlacedAt { get; set; }

    public decimal? Total { get; set; }

    public Customer? Customer { get; set; }

    public List<OrderLine>? Lines { get; set; }

    object? IKeyedEntity.Key => Id;

    // <custom-code>
    // </custom-code>
}
