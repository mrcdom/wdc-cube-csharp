// Generated from Metadata/entities/Customer.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Domain;

namespace Wdc.Generators.Tests.Sample.Domain.Sales;

public sealed class Customer : IKeyedEntity
{
    public static readonly EntityModel<Customer> Model = EntityModel.For(() => new Customer())
        .Key(ValueKinds.String, "code", c => c.Code, (c, value) => c.Code = value)
        .Field(ValueKinds.String, "name", c => c.Name, (c, value) => c.Name = value)
        .Field(ValueKinds.Date, "since", c => c.Since, (c, value) => c.Since = value)
        .Field(ValueKinds.Boolean, "active", c => c.Active, (c, value) => c.Active = value)
        .Field(ValueKinds.Uuid, "reference", c => c.Reference, (c, value) => c.Reference = value)
        .Field(ValueKinds.Double, "score", c => c.Score, (c, value) => c.Score = value)
        .Field(ValueKinds.Enum<Color>(), "favourite", c => c.Favourite, (c, value) => c.Favourite = value)
        .Field(ValueKinds.Bytes, "photo", c => c.Photo, (c, value) => c.Photo = value, inDefaultProjection: false)
        .Build();

    public string? Code { get; set; }

    public string? Name { get; set; }

    public DateOnly? Since { get; set; }

    public bool? Active { get; set; }

    public Guid? Reference { get; set; }

    public double? Score { get; set; }

    public Color? Favourite { get; set; }

    public byte[]? Photo { get; set; }

    object? IKeyedEntity.Key => Code;

    // <custom-code>
    // </custom-code>
}
