namespace Wdc.Generators.Tests;

/// <summary>
/// A description that uses what the store's does not: every field type, a key that is text and given by the
/// application, and an ordering by a reference. Its files are under Sample/ and are compiled with the tests.
/// </summary>
internal static class SampleModel
{
    public const string Namespace = "Wdc.Generators.Tests.Sample";

    public static CodeLayout Layout(string sample) => new(
        "SampleModel.cs",
        Path.Combine(sample, "Domain"), $"{Namespace}.Domain",
        Path.Combine(sample, "Persistence"), $"{Namespace}.Persistence");

    public static DomainModel Describe()
    {
        var model = new DomainModel();

        model.Entity("Customer", group: "Sales", table: "customer", alias: "cu")
            .Key("Code", FieldType.Text)
            .Field("Name", FieldType.Text)
            .Field("Since", FieldType.Date)
            .Field("Active", FieldType.Boolean)
            .Field("Reference", FieldType.Uuid, column: "external_reference")
            .Field("Score", FieldType.Double)
            .Field("Favourite", FieldType.Enum("Color", $"{Namespace}.Domain"))
            .Field("Photo", FieldType.Bytes, inDefaultProjection: false)
            .Filter("CustomerCode", Match.Equality, on: "Code")
            .Filter("Name", Match.Text)
            .Filter("Since", Match.Comparable)
            .Filter("Favourite", Match.Equality)
            .Ordering("ByName", SortColumn.Asc("Name"), SortColumn.Asc("Code"));

        model.Entity("Order", group: "Sales", table: "sales_order", alias: "so")
            .Key("Id", FieldType.Int64, generated: true)
            .Field("PlacedAt", FieldType.Instant)
            .Field("Total", FieldType.Decimal)
            .Reference("Customer", to: "Customer", column: "customer_code")
            .Collection("Lines", of: "OrderLine", column: "order_id", cascadeDelete: true)
            .Filter("CustomerCode", Match.Equality, on: "Customer")
            .Filter("Total", Match.Comparable)
            .CustomFilter("CustomerName", Match.Text, FieldType.Text)
            .Ordering("Newest", SortColumn.Desc("Id"))
            .Ordering("ByCustomer", SortColumn.Asc("Customer"), SortColumn.Desc("Id"));

        model.Entity("OrderLine", group: "Sales", table: "sales_order_line", alias: "ol")
            .Key("Id", FieldType.Int32, generated: true)
            .Field("Quantity", FieldType.Int32)
            .Reference("Order", to: "Order", column: "order_id")
            .Filter("OrderId", Match.Equality, on: "Order")
            .Ordering("OldestFirst", SortColumn.Asc("Id"));

        return model;
    }
}
