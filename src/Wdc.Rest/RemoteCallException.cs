using System.Net;

namespace Wdc.Rest;

/// <summary>A server answer that is not part of the contract (5xx, a proxy page).</summary>
public sealed class RemoteCallException : Exception
{
    /// <summary>Creates the exception with a default message.</summary>
    public RemoteCallException()
    {
    }

    /// <summary>Creates the exception with <paramref name="message"/>.</summary>
    public RemoteCallException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the exception with <paramref name="message"/>, caused by <paramref name="innerException"/>.</summary>
    public RemoteCallException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Creates the exception for an answer with <paramref name="status"/>.</summary>
    public RemoteCallException(HttpStatusCode status, string message)
        : base(message) => Status = status;

    /// <summary>The status the server answered with, when there was an answer.</summary>
    public HttpStatusCode? Status { get; }
}
