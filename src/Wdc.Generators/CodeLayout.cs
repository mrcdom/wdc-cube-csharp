namespace Wdc.Generators;

/// <summary>Where the code goes.</summary>
/// <param name="Source">What the header of each file names as its origin, such as the path of the description.</param>
/// <param name="DomainDirectory">Entities, criteria, orderings and contracts, in a folder per group.</param>
/// <param name="DomainNamespace">The namespace of that directory.</param>
/// <param name="PersistenceDirectory">The SQL repositories.</param>
/// <param name="PersistenceNamespace">The namespace of that directory.</param>
public sealed record CodeLayout(string Source, string DomainDirectory, string DomainNamespace,
    string PersistenceDirectory, string PersistenceNamespace);
