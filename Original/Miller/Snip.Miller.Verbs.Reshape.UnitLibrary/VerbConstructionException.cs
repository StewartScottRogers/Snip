namespace Snip.Miller.Verbs.Reshape;

/// <summary>mlr failed while constructing a verb, as with a regex that does not compile; the message is mlr's stderr line without its newline.</summary>
public sealed class VerbConstructionException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="VerbConstructionException"/> class.</summary>
    public VerbConstructionException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="VerbConstructionException"/> class.</summary>
    /// <param name="message">mlr's message, such as <c>mlr reshape: cannot compile regex [(]</c>.</param>
    public VerbConstructionException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="VerbConstructionException"/> class.</summary>
    /// <param name="message">mlr's message.</param>
    /// <param name="innerException">The error that caused it.</param>
    public VerbConstructionException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
