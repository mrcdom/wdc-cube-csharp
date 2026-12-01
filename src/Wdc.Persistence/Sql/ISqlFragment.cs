namespace Wdc.Persistence;

/// <summary>Something that renders itself into a statement.</summary>
public interface ISqlFragment
{
    /// <summary>Appends the fragment's text and parameters to <paramref name="writer"/>.</summary>
    void Render(SqlWriter writer);
}
