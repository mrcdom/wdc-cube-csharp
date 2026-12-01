namespace Wdc.Domain;

/// <summary>The caller is not authenticated (no session, or it expired). REST maps it to 401.</summary>
public class AuthenticationException : Exception
{
    /// <summary>Creates the exception with a default message.</summary>
    public AuthenticationException()
    {
    }

    /// <summary>Creates the exception with <paramref name="message"/>.</summary>
    public AuthenticationException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the exception with <paramref name="message"/>, caused by <paramref name="innerException"/>.</summary>
    public AuthenticationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
