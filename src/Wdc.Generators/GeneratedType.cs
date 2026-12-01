namespace Wdc.Generators;

/// <summary>Each type written for an entity.</summary>
internal enum GeneratedType
{
    /// <summary>The entity class and its model.</summary>
    Entity,

    /// <summary>The criteria class.</summary>
    Criteria,

    /// <summary>The enum of the orderings.</summary>
    OrderBy,

    /// <summary>The repository's interface, in the domain.</summary>
    Contract,

    /// <summary>The SQL repository, in the persistence.</summary>
    Repository,
}
