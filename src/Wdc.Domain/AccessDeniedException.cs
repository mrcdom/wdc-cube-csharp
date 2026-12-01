namespace Wdc.Domain;

/// <summary>The caller is authenticated but may not do this. REST maps it to 403.</summary>
public class AccessDeniedException : Exception
{
    /// <summary>Creates the exception with a default message.</summary>
    public AccessDeniedException()
    {
    }

    /// <summary>Creates the exception with <paramref name="message"/>.</summary>
    public AccessDeniedException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the exception with <paramref name="message"/>, caused by <paramref name="innerException"/>.</summary>
    public AccessDeniedException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
