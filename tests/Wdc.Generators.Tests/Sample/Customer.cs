namespace Wdc.Generators.Tests.Sample;

[Entity(Key = nameof(Code), OutOfDefaultProjection = [nameof(Secret)], Ignore = [nameof(Selected)])]
public sealed partial class Customer
{
    public long? Code { get; set; }

    public string? FullName { get; set; }

    public string? Secret { get; set; }

    /// <summary>State of a screen, not of the customer.</summary>
    public bool Selected { get; set; }
}
