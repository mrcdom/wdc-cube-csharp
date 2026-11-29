using Wdc.Domain;

namespace Wdc.Generators.Tests.Sample;

public sealed partial class CustomerCriteria : Criteria<CustomerCriteria, Customer>
{
    public partial Criterion<CustomerCriteria, long?> CustomerId { get; }
}
