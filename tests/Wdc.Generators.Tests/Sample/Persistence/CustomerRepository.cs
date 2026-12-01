// Generated from Metadata/entities/Customer.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Generators.Tests.Sample.Domain.Sales;
using Wdc.Persistence;

namespace Wdc.Generators.Tests.Sample.Persistence;

public sealed class CustomerRepository(Database database)
    : SqlRepository<Customer, CustomerCriteria, string>(database, Mapping), ICustomerRepository
{
    public static readonly EntityMapping<Customer> Mapping = EntityMapping.For(Customer.Model, "customer", "cu")
        .Key("code")
        .Column("name")
        .Column("since")
        .Column("active")
        .Column("reference", "external_reference")
        .Column("score")
        .Column("favourite")
        .Column("photo")
        .Conditions<CustomerCriteria>(Conditions)
        .Ordering<CustomerOrderBy>(order => order switch
        {
            _ => [SortSpec.Asc("name"), SortSpec.Asc("code")], // ByName
        })
        .Build();

    /// <summary>The criteria of Customer as SQL conditions on its table.</summary>
    private static ISqlFragment? Conditions(CustomerCriteria criteria, FilterContext context) => Sql.And([
        context.Translate("code", criteria.CustomerCode),
        context.Translate("name", criteria.Name),
        context.Translate("since", criteria.Since),
        context.Translate("favourite", criteria.Favourite),
        context.AnyOf(criteria.AnyOf, group => Conditions(group, context)),
    ]);

    // <custom-code>
    // </custom-code>
}
