namespace Snip.Gdu.Scanner.Filters;

/// <summary>Thrown when a filter option's value cannot be used; the message is gdu's text after <c>Error: </c>.</summary>
public sealed class ScanFilterException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="ScanFilterException"/> class with no reason.</summary>
    public ScanFilterException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ScanFilterException"/> class.</summary>
    /// <param name="message">gdu's text after <c>Error: </c>.</param>
    public ScanFilterException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ScanFilterException"/> class.</summary>
    /// <param name="message">gdu's text after <c>Error: </c>.</param>
    /// <param name="innerException">The failure that caused it.</param>
    public ScanFilterException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
