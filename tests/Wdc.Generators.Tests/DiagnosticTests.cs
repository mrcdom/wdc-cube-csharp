namespace Wdc.Generators.Tests;

/// <summary>Each mistake is reported at compile time.</summary>
public sealed class DiagnosticTests
{
    private const string Item = "[Entity] public partial class Item { public long? Id { get; set; } }\n";

    private const string Filter = "public partial class ItemCriteria : Criteria<ItemCriteria, Item> { }\n";

    [Theory]
    [InlineData("WDCG001", "[Entity] public class A { public long? Id { get; set; } }")]
    [InlineData("WDCG002", "[Entity] public partial class A { public long? Id { get; set; } public object? Other { get; set; } }")]
    [InlineData("WDCG003", "[Entity] public partial class A { public string? Name { get; set; } }")]
    [InlineData("WDCG004", "[Entity(Ignore = [\"Nope\"])] public partial class A { public long? Id { get; set; } }")]
    [InlineData("WDCG004", "[Entity(OutOfDefaultProjection = [\"Nope\"])] public partial class A { public long? Id { get; set; } }")]
    [InlineData("WDCG005", "[Entity] public partial class A { public long? Id { get; set; } public int Count { get; set; } }")]
    [InlineData("WDCG005", "[Entity] public partial class A { public long? Id { get; set; } public string Name { get; set; } = \"\"; }")]
    [InlineData("WDCG006", "[Entity] public partial class A { public long? Id { get; set; } private string? _n; public string? Name { get => _n; set => _n = value; } }")]
    [InlineData("WDCG007", "public class B { } [Entity] public partial class A : B { public long? Id { get; set; } }")]
    public void AnEntityMistake(string id, string source)
    {
        Assert.Contains(id, Driven.Run(source).Diagnostics);
    }

    [Theory]
    [InlineData("WDCG008", "public partial class C : Criteria<C, Item> { public C() { } public partial TextCriterion<C> Name { get; } }")]
    [InlineData("WDCG009", "public partial class C : Criteria<C, Item> { public partial Criterion<C, int> Amount { get; } }")]
    public void ACriteriaMistake(string id, string source)
    {
        Assert.Contains(id, Driven.Run(Item + source).Diagnostics);
    }

    [Theory]
    [InlineData("WDCG004", "[SqlTable(typeof(Item), \"item\", \"it\"), Column(\"Nope\", \"x\")] public partial class R(Database d) : SqlRepository<Item, ItemCriteria, long>(d, Mapping);")]
    [InlineData("WDCG004", "[SqlTable(typeof(Item), \"item\", \"it\"), Reference(\"Id\", \"x\")] public partial class R(Database d) : SqlRepository<Item, ItemCriteria, long>(d, Mapping);")]
    [InlineData("WDCG010", "[SqlTable(typeof(Item), \"item\", \"it\")] public partial class R { }")]
    [InlineData("WDCG011", "public class Hand { } public partial class HandCriteria : Criteria<HandCriteria, Hand> { } [SqlTable(typeof(Hand), \"hand\", \"h\")] public partial class R(Database d) : SqlRepository<Hand, HandCriteria, long>(d, null!);")]
    public void ARepositoryMistake(string id, string source)
    {
        Assert.Contains(id, Driven.Run(Item + Filter + source).Diagnostics);
    }

    private const string Parent = Item + """
        [Entity] public partial class Box { public long? Id { get; set; } public List<Item>? Items { get; set; } }
        public partial class BoxCriteria : Criteria<BoxCriteria, Box> { }

        """;

    private const string Boxes = "public partial class Boxes(Database d) : SqlRepository<Box, BoxCriteria, long>(d, Mapping);";

    [Fact]
    public void ACollectionWithoutItsColumn()
    {
        var (diagnostics, _, _) = Driven.Run(Parent + "[SqlTable(typeof(Box), \"box\", \"b\")] " + Boxes);

        Assert.Equal(["WDCG012"], diagnostics);
    }

    [Fact]
    public void AChildWithoutARepository()
    {
        var (diagnostics, _, _) = Driven.Run(Parent + "[SqlTable(typeof(Box), \"box\", \"b\"), Collection(\"Items\", \"box_id\")] " + Boxes);

        Assert.Equal(["WDCG013"], diagnostics);
    }

    [Fact]
    public void TwoCriteriaForTheChildOfACollection()
    {
        var (diagnostics, _, _) = Driven.Run(Parent + Filter + "public class Other : Criteria<Other, Item> { }");

        Assert.Equal(["WDCG014"], diagnostics);
    }

    [Fact]
    public void AVirtualCriterionWithoutItsCondition_DoesNotCompile()
    {
        var (diagnostics, _, compilation) = Driven.Run(Item + """
            public partial class ItemCriteria : Criteria<ItemCriteria, Item> { public partial TextCriterion<ItemCriteria> Owner { get; } }
            [SqlTable(typeof(Item), "item", "it")] public partial class R(Database d) : SqlRepository<Item, ItemCriteria, long>(d, Mapping);
            """);

        Assert.Empty(diagnostics);
        Assert.Contains(Driven.Errors(compilation), e => e.Contains("CS8795", StringComparison.Ordinal) && e.Contains("OwnerCondition", StringComparison.Ordinal));
    }

    [Fact]
    public void EntitiesOfAnotherAssembly_AreReadFromWhatWasGeneratedOnThem()
    {
        var (domainDiagnostics, _, domain) = Driven.Run("""
            namespace Shop
            {
                [Entity] public partial class Owner { public long? Id { get; set; } public string? FullName { get; set; } }
                [Entity] public partial class Pet
                {
                    public long? Id { get; set; }
                    public string? PetName { get; set; }
                    public Owner? Owner { get; set; }
                    public long? OwnerKey => Owner?.Id;
                    public long? OwnerShortcut { get => Owner?.Id; set => Owner = new Owner { Id = value }; }
                }
                public partial class OwnerCriteria : Criteria<OwnerCriteria, Owner> { }
                public partial class PetCriteria : Criteria<PetCriteria, Pet>
                {
                    public partial Criterion<PetCriteria, long?> PetId { get; }
                    public partial TextCriterion<PetCriteria> PetName { get; }
                    public partial Criterion<PetCriteria, long?> OwnerId { get; }
                }
            }
            """);
        Assert.Empty(domainDiagnostics);

        var (diagnostics, generated, persistence) = Driven.Run("""
            using Shop;
            [SqlTable(typeof(Owner), "owner", "ow")]
            public partial class Owners(Database d) : SqlRepository<Owner, OwnerCriteria, long>(d, Mapping);
            [SqlTable(typeof(Pet), "pet", "pt", GeneratedKey = true), Reference(nameof(Pet.Owner), "owner_ref")]
            public partial class Pets(Database d) : SqlRepository<Pet, PetCriteria, long>(d, Mapping);
            """, Driven.Image(domain));

        Assert.Empty(diagnostics);
        Assert.Empty(Driven.Errors(persistence));
        Assert.Contains(".Key(\"id\", generated: true)", generated, StringComparison.Ordinal);
        Assert.Contains(".Column(\"fullName\", \"full_name\")", generated, StringComparison.Ordinal);
        Assert.Contains(".Column(\"petName\", \"pet_name\")", generated, StringComparison.Ordinal);
        Assert.Contains(".Reference(\"owner\", \"owner_ref\", static () => global::Owners.Mapping)", generated, StringComparison.Ordinal);
        Assert.Contains("t.Translate(\"id\", criteria.PetId)", generated, StringComparison.Ordinal);
        Assert.Contains("t.Translate(\"pet_name\", criteria.PetName)", generated, StringComparison.Ordinal);
        Assert.Contains("t.Translate(\"owner_ref\", criteria.OwnerId)", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("ownerShortcut", generated, StringComparison.Ordinal);
    }
}
