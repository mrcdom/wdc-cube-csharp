namespace Wdc.Domain;

/// <summary>An operation of a repository, for authorization.</summary>
public enum RepositoryOperation
{
    /// <summary>Inserting a row.</summary>
    Insert,

    /// <summary>Updating a row.</summary>
    Update,

    /// <summary>Deleting the rows of a criteria.</summary>
    Delete,

    /// <summary>Counting the rows of a criteria.</summary>
    Count,

    /// <summary>Fetching the rows of a criteria.</summary>
    Fetch,

    /// <summary>Fetching one page of the rows of a criteria, with the total.</summary>
    FetchPage,

    /// <summary>Fetching one row by its key.</summary>
    FetchById,
}
