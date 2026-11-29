using Wdc.Persistence;

namespace Wdc.Generators.Tests.Sample;

[SqlTable(typeof(OrderLine), "order_line", "ol")]
[Reference(nameof(OrderLine.Order), "order_id")]
public sealed partial class OrderLineRepository(Database database)
    : SqlRepository<OrderLine, OrderLineCriteria, long>(database, Mapping);
