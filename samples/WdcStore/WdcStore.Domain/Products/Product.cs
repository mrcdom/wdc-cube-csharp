using Wdc.Generators;

namespace WdcStore.Domain.Products;

[Entity]
public sealed partial class Product
{
    public long? Id { get; set; }

    public string? Name { get; set; }

    public decimal? Price { get; set; }

    /// <summary>HTML: a <c>&lt;ul&gt;&lt;li&gt;</c> list, or plain text.</summary>
    public string? Description { get; set; }

    /// <summary>PNG bytes. Only comes when asked for.</summary>
    public byte[]? Image { get; set; }
}
