namespace Wdc.Rest.Server;

/// <summary>Where a remote transaction is.</summary>
public enum RemoteTransactionStatus
{
    /// <summary>Never begun, forgotten after it finished, or not the caller's.</summary>
    Unknown,

    /// <summary>Open, taking requests.</summary>
    Open,

    /// <summary>Committed.</summary>
    Committed,

    /// <summary>Rolled back, by the client, by a failed request or by the timeout.</summary>
    RolledBack,
}
