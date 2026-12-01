// Generated from WdcStore.Generators/Metadata/entities/Product.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Domain;

namespace WdcStore.Domain.Products;

public sealed class Product : IKeyedEntity
{
    public static readonly EntityModel<Product> Model = EntityModel.For(() => new Product())
        .Key(ValueKinds.Int64, "id", p => p.Id, (p, value) => p.Id = value)
        .Field(ValueKinds.String, "name", p => p.Name, (p, value) => p.Name = value)
        .Field(ValueKinds.Decimal, "price", p => p.Price, (p, value) => p.Price = value)
        .Field(ValueKinds.String, "description", p => p.Description, (p, value) => p.Description = value)
        .Field(ValueKinds.Bytes, "image", p => p.Image, (p, value) => p.Image = value, inDefaultProjection: false)
        .Build();

    public long? Id { get; set; }

    public string? Name { get; set; }

    public decimal? Price { get; set; }

    /// <summary>HTML: a <c>&lt;ul&gt;&lt;li&gt;</c> list, or plain text.</summary>
    public string? Description { get; set; }

    /// <summary>PNG bytes. Only comes when asked for.</summary>
    public byte[]? Image { get; set; }

    object? IKeyedEntity.Key => Id;

    // <custom-code>
    // </custom-code>
}
