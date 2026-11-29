using Wdc.Persistence;

namespace Wdc.Generators.Tests.Sample;

[SqlTable(typeof(Order), "orders", "od")]
[Column(nameof(Order.Note), "remarks")]
[Criterion(nameof(OrderCriteria.Remark), "remarks")]
[Reference(nameof(Order.Customer), "customer_code")]
[Collection(nameof(Order.Lines), "order_id", CascadeDelete = true)]
public sealed partial class OrderRepository(Database database)
    : SqlRepository<Order, OrderCriteria, long>(database, Mapping)
{
    private static partial IReadOnlyList<SortSpec> Sorting(OrderOrderBy order) => [SortSpec.Desc("id")];

    private static partial ISqlFragment? CustomerNameCondition(OrderCriteria criteria, FilterContext t) =>
        FilterContext.Asks(criteria.CustomerName) ? t.Translate("customer_name", criteria.CustomerName) : null;
}
