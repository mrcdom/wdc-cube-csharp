using Wdc.Domain;
using Wdc.Generators.Tests.Sample;

namespace Wdc.Generators.Tests;

/// <summary>What the compiler generated for Sample/ is what would be written by hand.</summary>
public sealed class GeneratedCodeTests
{
    [Fact]
    public void TheModel_HasTheStoredFields_InTheOrderDeclared()
    {
        var expected = EntityModel.For(() => new Order())
            .Key(ValueKinds.Int64, "id", o => o.Id, (o, v) => o.Id = v)
            .Field(ValueKinds.Instant, "buyDate", o => o.BuyDate, (o, v) => o.BuyDate = v)
            .Field(ValueKinds.Enum<Color>(), "color", o => o.Color, (o, v) => o.Color = v)
            .Field(ValueKinds.Bytes, "receipt", o => o.Receipt, (o, v) => o.Receipt = v, inDefaultProjection: false)
            .Field(ValueKinds.String, "note", o => o.Note, (o, v) => o.Note = v)
            .Reference("customer", o => o.Customer, (o, v) => o.Customer = v, () => Customer.Model)
            .Collection("lines", o => o.Lines, (o, v) => o.Lines = v, () => OrderLine.Model, () => new OrderLineCriteria())
            .Build();

        Assert.Equal(Describe(expected), Describe(Order.Model));
        Assert.Equal("Order", Order.Model.Name);
    }

    [Fact]
    public void TheEntityAttribute_ChoosesTheKey_AndWhatIsOutOfReach()
    {
        Assert.Equal(["code key default", "fullName scalar default", "secret scalar"], Describe(Customer.Model));
    }

    [Fact]
    public void TheEntity_IsKeyed()
    {
        Assert.Equal(7L, ((IKeyedEntity)new Customer { Code = 7 }).Key);
        Assert.Equal(3L, ((IKeyedEntity)new Order { Id = 3 }).Key);
    }

    [Fact]
    public void TheCriteria_HasACriterionPerPartialProperty()
    {
        var criteria = new OrderCriteria();

        Assert.Equal(["orderId", "buyDate", "color", "customerId", "customerName", "remark"],
            criteria.Criterions.Select(c => c.Name));
        Assert.Same(criteria, criteria.CustomerId.Eq(1L).OrderId.Eq(2L));
        Assert.True(criteria.HasFilter);
    }

    [Fact]
    public void TheCascadedCollection_CarriesItsChildsCriteria()
    {
        var lines = (IFieldModel)Order.Model.Find("lines")!;

        Assert.IsType<OrderLineCriteria>(lines.NewCriteria!());
    }

    [Fact]
    public void TheMappings_AreBuilt()
    {
        Assert.Same(Order.Model, OrderRepository.Mapping.Model);
        Assert.Same(Customer.Model, CustomerRepository.Mapping.Model);
        Assert.Same(OrderLine.Model, OrderLineRepository.Mapping.Model);
    }

    private static List<string> Describe(IEntityModel model) =>
        model.Fields.Select(f => string.Join(' ', new[]
        {
            f.Name,
            f.IsKey ? "key" : f.Kind.ToString().ToLowerInvariant(),
            f.InDefaultProjection ? "default" : null,
        }.Where(part => part is not null))).ToList();
}
