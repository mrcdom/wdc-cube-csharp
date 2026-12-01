namespace Wdc.Domain;

/// <summary>Too many transactions open (in total or for one owner). REST maps it to 429.</summary>
public class TransactionLimitExceededException : TooManyRequestsException
{
    /// <summary>Creates the exception with a default message.</summary>
    public TransactionLimitExceededException()
    {
    }

    /// <summary>Creates the exception with <paramref name="message"/>.</summary>
    public TransactionLimitExceededException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the exception with <paramref name="message"/> and how long to wait before trying again.</summary>
    public TransactionLimitExceededException(string message, TimeSpan? retryAfter)
        : base(message, retryAfter)
    {
    }

    /// <summary>Creates the exception with <paramref name="message"/>, caused by <paramref name="innerException"/>.</summary>
    public TransactionLimitExceededException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
