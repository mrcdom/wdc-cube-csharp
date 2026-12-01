namespace Wdc.Generators;

/// <summary>A field an ordering sorts by.</summary>
internal sealed record SortColumn
{
    private SortColumn(string field, bool descending)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(field);
        Field = field;
        Descending = descending;
    }

    /// <summary>The field's name.</summary>
    public string Field { get; }

    /// <summary>Whether it sorts from the largest value down.</summary>
    public bool Descending { get; }

    /// <summary>Sorts by <paramref name="field"/>, ascending.</summary>
    public static SortColumn Asc(string field) => new(field, descending: false);

    /// <summary>Sorts by <paramref name="field"/>, descending.</summary>
    public static SortColumn Desc(string field) => new(field, descending: true);
}
