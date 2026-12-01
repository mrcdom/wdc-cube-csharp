namespace Wdc.Domain;

/// <summary>Implemented by every entity: its key, for references, graphs and fetching by id.</summary>
public interface IKeyedEntity
{
    /// <summary>The key, boxed; null while the entity has none (not inserted yet).</summary>
    object? Key { get; }
}
