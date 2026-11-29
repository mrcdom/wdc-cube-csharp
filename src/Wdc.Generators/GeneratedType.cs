namespace Wdc.Generators;

/// <summary>Each type written for an entity.</summary>
public enum GeneratedType
{
    Entity,

    Criteria,

    OrderBy,

    /// <summary>The repository's interface, in the domain.</summary>
    Contract,

    /// <summary>The SQL repository, in the persistence.</summary>
    Repository,
}
