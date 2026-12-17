namespace Snip.Miller.Formats.Abstractions;

/// <summary>A reader or writer could not go on; its message is Miller's whole stderr line, without the line feed, and Miller exits 1.</summary>
public sealed class MillerFormatException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="MillerFormatException"/> class.</summary>
    public MillerFormatException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="MillerFormatException"/> class.</summary>
    /// <param name="message">Miller's stderr line, such as <c>mlr: empty IRS</c>.</param>
    public MillerFormatException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="MillerFormatException"/> class.</summary>
    /// <param name="message">Miller's stderr line.</param>
    /// <param name="innerException">The error behind it.</param>
    public MillerFormatException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
