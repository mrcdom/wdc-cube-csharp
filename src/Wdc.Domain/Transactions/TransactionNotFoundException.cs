namespace Wdc.Domain;

/// <summary>A transaction that does not exist (any more): unknown, expired or already finished. REST maps it to 410.</summary>
public class TransactionNotFoundException : TransactionSystemException
{
    /// <summary>Creates the exception with a default message.</summary>
    public TransactionNotFoundException()
    {
    }

    /// <summary>Creates the exception with <paramref name="message"/>.</summary>
    public TransactionNotFoundException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the exception with <paramref name="message"/>, caused by <paramref name="innerException"/>.</summary>
    public TransactionNotFoundException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
