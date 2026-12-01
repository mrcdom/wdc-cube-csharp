namespace Wdc.Domain;

/// <summary>
/// Refused for now: too many requests, or too much open at once. REST maps it to 429, with <c>Retry-After</c> when
/// <see cref="RetryAfter"/> is known.
/// </summary>
public class TooManyRequestsException : Exception
{
    /// <summary>Creates the exception with a default message.</summary>
    public TooManyRequestsException()
    {
    }

    /// <summary>Creates the exception with <paramref name="message"/>.</summary>
    public TooManyRequestsException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the exception with <paramref name="message"/> and how long to wait before trying again.</summary>
    public TooManyRequestsException(string message, TimeSpan? retryAfter)
        : base(message)
    {
        RetryAfter = retryAfter;
    }

    /// <summary>Creates the exception with <paramref name="message"/>, caused by <paramref name="innerException"/>.</summary>
    public TooManyRequestsException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>How long to wait before trying again, when known.</summary>
    public TimeSpan? RetryAfter { get; }
}
