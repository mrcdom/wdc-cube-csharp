using Wdc.Persistence;

namespace Wdc.Generators.Tests.Sample;

[SqlTable(typeof(Customer), "customer", "cu", GeneratedKey = true)]
public sealed partial class CustomerRepository(Database database)
    : SqlRepository<Customer, CustomerCriteria, long>(database, Mapping);
