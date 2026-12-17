namespace Snip.Gdu.Report.Json;

/// <summary>Thrown while reading a gdu JSON export, with the message gdu prints after <c>reading analysis: </c>.</summary>
public sealed class GoJsonException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="GoJsonException"/> class.</summary>
    public GoJsonException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GoJsonException"/> class with gdu's message.</summary>
    /// <param name="message">The message gdu prints.</param>
    public GoJsonException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GoJsonException"/> class with gdu's message and its cause.</summary>
    /// <param name="message">The message gdu prints.</param>
    /// <param name="innerException">The cause.</param>
    public GoJsonException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
