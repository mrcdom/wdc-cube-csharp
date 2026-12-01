namespace Wdc.Persistence;

/// <summary>A column to sort by.</summary>
public sealed record SortSpec(string Column, bool Descending = false)
{
    /// <summary>Sorts by <paramref name="column"/>, ascending.</summary>
    public static SortSpec Asc(string column) => new(column);

    /// <summary>Sorts by <paramref name="column"/>, descending.</summary>
    public static SortSpec Desc(string column) => new(column, Descending: true);
}
