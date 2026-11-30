namespace Wdc.Generators;

/// <summary>A field an ordering sorts by.</summary>
public sealed record SortColumn
{
    private SortColumn(string field, bool descending)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(field);
        Field = field;
        Descending = descending;
    }

    public string Field { get; }

    public bool Descending { get; }

    public static SortColumn Asc(string field) => new(field, descending: false);

    public static SortColumn Desc(string field) => new(field, descending: true);
}
