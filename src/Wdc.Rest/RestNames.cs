namespace Wdc.Rest;

/// <summary>Names on the wire, shared with the Kotlin version.</summary>
public static class RestNames
{
    /// <summary>The remote transaction a request belongs to.</summary>
    public const string TransactionHeader = "X-Tx-Id";

    /// <summary>Identifies one client instance (one app on one device); part of a remote transaction's owner.</summary>
    public const string ClientHeader = "X-Client-Id";

    /// <summary>The route that inserts an entity.</summary>
    public const string Insert = "insert";

    /// <summary>The route that updates an entity.</summary>
    public const string Update = "update";

    /// <summary>The route that deletes the entities of a criteria.</summary>
    public const string Delete = "delete";

    /// <summary>The route that counts the entities of a criteria.</summary>
    public const string Count = "count";

    /// <summary>The route that fetches the entities of a criteria.</summary>
    public const string Fetch = "fetch";

    /// <summary>The route that fetches one page of the entities of a criteria, with the total.</summary>
    public const string FetchPage = "fetch-page";

    /// <summary>The route that fetches one entity by its key.</summary>
    public const string FetchById = "fetch-by-id";

    /// <summary>Where the remote transaction routes are served.</summary>
    public const string TransactionBase = "/api/tx";
}
