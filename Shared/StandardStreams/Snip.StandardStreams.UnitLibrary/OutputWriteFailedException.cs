namespace Snip.StandardStreams;

/// <summary>A write to standard output failed for a reason other than a gone reader, as on a full disk (ADR-0598).</summary>
public sealed class OutputWriteFailedException : IOException
{
    /// <summary>Makes the exception with its usual message.</summary>
    public OutputWriteFailedException()
        : this("The output could not be written.")
    {
    }

    /// <summary>Makes the exception.</summary>
    /// <param name="message">What the system says went wrong.</param>
    public OutputWriteFailedException(string message)
        : base(message)
    {
    }

    /// <summary>Makes the exception.</summary>
    /// <param name="message">What the system says went wrong.</param>
    /// <param name="innerException">What caused it.</param>
    public OutputWriteFailedException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Makes the exception.</summary>
    /// <param name="message">What the system says went wrong.</param>
    /// <param name="errorNumber">The system's error number, which <see cref="Exception.HResult"/> then gives.</param>
    public OutputWriteFailedException(string message, int errorNumber)
        : base(message, errorNumber)
    {
    }
}
