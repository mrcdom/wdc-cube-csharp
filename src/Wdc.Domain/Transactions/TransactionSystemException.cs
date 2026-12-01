namespace Wdc.Domain;

/// <summary>The transaction infrastructure failed (begin, commit, rollback), as opposed to the work itself.</summary>
public class TransactionSystemException : Exception
{
    /// <summary>Creates the exception with a default message.</summary>
    public TransactionSystemException()
    {
    }

    /// <summary>Creates the exception with <paramref name="message"/>.</summary>
    public TransactionSystemException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the exception with <paramref name="message"/>, caused by <paramref name="innerException"/>.</summary>
    public TransactionSystemException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
