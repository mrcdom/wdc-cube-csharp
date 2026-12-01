// Generated from Metadata/entities/OrderLine.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Generators.Tests.Sample.Domain.Sales;
using Wdc.Persistence;

namespace Wdc.Generators.Tests.Sample.Persistence;

public sealed class OrderLineRepository(Database database)
    : SqlRepository<OrderLine, OrderLineCriteria, int>(database, Mapping), IOrderLineRepository
{
    public static readonly EntityMapping<OrderLine> Mapping =
        EntityMapping.For(OrderLine.Model, "sales_order_line", "ol")
            .Key("id", generated: true)
            .Column("quantity")
            .Reference("order", "order_id", () => OrderRepository.Mapping)
            .Conditions<OrderLineCriteria>(Conditions)
            .Ordering<OrderLineOrderBy>(order => order switch
            {
                _ => [SortSpec.Asc("id")], // OldestFirst
            })
            .Build();

    /// <summary>The criteria of OrderLine as SQL conditions on its table.</summary>
    private static ISqlFragment? Conditions(OrderLineCriteria criteria, FilterContext context) => Sql.And([
        context.Translate("order_id", criteria.OrderId),
        context.AnyOf(criteria.AnyOf, group => Conditions(group, context)),
    ]);

    // <custom-code>
    // </custom-code>
}
