namespace Snip.Miller.Formats.FormatCatalogue;

/// <summary>A format name mlr 6.24.0 accepts, such as <c>yaml</c> or <c>box</c>, whose reader or writer snip has not ported yet.</summary>
public sealed class FormatNotYetPortedException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="FormatNotYetPortedException"/> class.</summary>
    public FormatNotYetPortedException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="FormatNotYetPortedException"/> class.</summary>
    /// <param name="message">The format's name.</param>
    public FormatNotYetPortedException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="FormatNotYetPortedException"/> class.</summary>
    /// <param name="message">The format's name.</param>
    /// <param name="innerException">The error behind it.</param>
    public FormatNotYetPortedException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
