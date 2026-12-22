namespace Snip.StandardStreams;

/// <summary>A write to standard output or error failed because the program reading the pipe has gone, as <c>head</c> does.</summary>
public sealed class OutputReaderGoneException : IOException
{
    /// <summary>Makes the exception with its usual message.</summary>
    public OutputReaderGoneException()
        : this("The program reading the output has gone.")
    {
    }

    /// <summary>Makes the exception.</summary>
    /// <param name="message">What happened.</param>
    public OutputReaderGoneException(string message)
        : base(message)
    {
    }

    /// <summary>Makes the exception.</summary>
    /// <param name="message">What happened.</param>
    /// <param name="innerException">What caused it.</param>
    public OutputReaderGoneException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
