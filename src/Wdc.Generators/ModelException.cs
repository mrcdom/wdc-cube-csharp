namespace Wdc.Generators;

/// <summary>The description is wrong, or a file cannot be written over without losing code.</summary>
public sealed class ModelException : Exception
{
    /// <summary>Creates the exception with a default message.</summary>
    public ModelException()
    {
    }

    /// <summary>Creates the exception with <paramref name="message"/>.</summary>
    public ModelException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the exception with <paramref name="message"/>, caused by <paramref name="innerException"/>.</summary>
    public ModelException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
