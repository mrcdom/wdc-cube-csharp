namespace Wdc.Domain;

/// <summary>A request that cannot be honoured as asked (unknown ordering, delete without a filter). REST maps it to 400.</summary>
public class InvalidRequestException : Exception
{
    /// <summary>Creates the exception with a default message.</summary>
    public InvalidRequestException()
    {
    }

    /// <summary>Creates the exception with <paramref name="message"/>.</summary>
    public InvalidRequestException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the exception with <paramref name="message"/>, caused by <paramref name="innerException"/>.</summary>
    public InvalidRequestException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
