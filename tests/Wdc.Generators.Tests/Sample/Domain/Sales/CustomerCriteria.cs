// Generated from Metadata/entities/Customer.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Domain;

namespace Wdc.Generators.Tests.Sample.Domain.Sales;

public sealed class CustomerCriteria : Criteria<CustomerCriteria, Customer, CustomerOrderBy>
{
    public CustomerCriteria()
    {
        CustomerCode = Equality(ValueKinds.String, "customerCode");
        Name = Text("name");
        Since = Comparable(ValueKinds.Date, "since");
        Favourite = Equality(ValueKinds.Enum<Color>(), "favourite");
    }

    public Criterion<CustomerCriteria, string?> CustomerCode { get; }

    public TextCriterion<CustomerCriteria> Name { get; }

    public ComparableCriterion<CustomerCriteria, DateOnly?> Since { get; }

    public Criterion<CustomerCriteria, Color?> Favourite { get; }

    // <custom-code>
    // </custom-code>
}
