using System.Runtime.CompilerServices;
using Wdc.Generators.Tests.Sample.Domain;
using Wdc.Generators.Tests.Sample.Domain.Sales;
using Wdc.Generators.Tests.Sample.Persistence;

namespace Wdc.Generators.Tests;

/// <summary>
/// The sample's files: in step with its description (Metadata/ for the entities, SampleScopes for the wires), and
/// working as compiled. The sample uses what the store does not: every field type, a key that is text and given by the
/// application, an enum, and an ordering by a reference.
/// </summary>
public sealed class SampleTests
{
    private static string Folder([CallerFilePath] string here = "") => Path.Combine(Path.GetDirectoryName(here)!, "Sample");

    private static string Metadata([CallerFilePath] string here = "") => Path.Combine(Path.GetDirectoryName(here)!, "Metadata");

    [Fact]
    public void TheFiles_AreInStepWithTheDescription()
    {
        if (Environment.GetEnvironmentVariable("WDC_REGENERATE") == "1")
        {
            CodeGenerator.Write(Metadata());
        }

        var wires = SampleScopes.Layout(Folder());
        if (Environment.GetEnvironmentVariable("WDC_REGENERATE") == "1")
        {
            SampleScopes.Describe().Write(wires);
        }

        var files = CodeGenerator.Render(Metadata(), File.ReadAllText)
            .Concat(SampleScopes.Describe().Render(wires, File.ReadAllText));
        foreach (var file in files)
        {
            Assert.True(File.ReadAllText(file.Path).ReplaceLineEndings("\n") == file.Content,
                $"{file.Path} is out of date: run these tests with WDC_REGENERATE=1.");
        }
    }

    [Fact]
    public void TheModelsAndCriteria_AreTheDescribedOnes()
    {
        Assert.Equal(["code", "name", "since", "active", "reference", "score", "favourite", "photo"],
            Customer.Model.Fields.Select(f => f.Name));
        Assert.False(Customer.Model.Fields[^1].InDefaultProjection);
        Assert.Equal("ana", ((Wdc.Domain.IKeyedEntity)new Customer { Code = "ana" }).Key);
        Assert.Equal(["customerCode", "total", "customerName"], new OrderCriteria().Criterions.Select(c => c.Name));

        var criteria = new CustomerCriteria();
        criteria.Favourite.Eq(Color.Blue);
        Assert.Contains("favourite", criteria.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void TheMappings_PointAtEachOther()
    {
        Assert.NotNull(CustomerRepository.Mapping);
        Assert.NotNull(OrderRepository.Mapping);
        Assert.NotNull(OrderLineRepository.Mapping);
    }
}
