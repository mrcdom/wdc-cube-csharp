namespace Wdc.Domain;

/// <summary>
/// A transaction in a state that does not allow the request: in use by another request, doomed by a failed request,
/// asked the opposite of how it finished, or a write without the transaction its owner has open. REST maps it to
/// 409.
/// </summary>
public class TransactionConflictException : TransactionSystemException
{
    /// <summary>Creates the exception with a default message.</summary>
    public TransactionConflictException()
    {
    }

    /// <summary>Creates the exception with <paramref name="message"/>.</summary>
    public TransactionConflictException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the exception with <paramref name="message"/>, caused by <paramref name="innerException"/>.</summary>
    public TransactionConflictException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
