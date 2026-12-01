// Generated from Metadata/entities/Order.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Generators.Tests.Sample.Domain.Sales;
using Wdc.Persistence;

namespace Wdc.Generators.Tests.Sample.Persistence;

public sealed class OrderRepository(Database database)
    : SqlRepository<Order, OrderCriteria, long>(database, Mapping), IOrderRepository
{
    public static readonly EntityMapping<Order> Mapping = EntityMapping.For(Order.Model, "sales_order", "so")
        .Key("id", generated: true)
        .Column("placedAt", "placed_at")
        .Column("total")
        .Reference("customer", "customer_code", () => CustomerRepository.Mapping)
        .Collection("lines", "order_id", () => OrderLineRepository.Mapping, cascadeDelete: true)
        .Conditions<OrderCriteria>(Conditions)
        .Ordering<OrderOrderBy>(order => order switch
        {
            OrderOrderBy.ByCustomer => [SortSpec.Asc("customer_code"), SortSpec.Desc("id")],
            _ => [SortSpec.Desc("id")], // Newest
        })
        .Build();

    /// <summary>The criteria of Order as SQL conditions on its table.</summary>
    private static ISqlFragment? Conditions(OrderCriteria criteria, FilterContext context) => Sql.And([
        context.Translate("customer_code", criteria.CustomerCode),
        context.Translate("total", criteria.Total),
        CustomerNameCondition(criteria, context), // not a column: written in the custom area
        context.AnyOf(criteria.AnyOf, group => Conditions(group, context)),
    ]);

    // <custom-code>
    private static ISqlFragment? CustomerNameCondition(OrderCriteria criteria, FilterContext context) =>
        FilterContext.Asks(criteria.CustomerName)
            ? context.Translate(Sql.Column("cu", "name"), criteria.CustomerName)
            : null;
    // </custom-code>
}
