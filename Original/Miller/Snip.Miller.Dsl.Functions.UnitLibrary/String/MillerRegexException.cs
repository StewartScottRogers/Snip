namespace Snip.Miller.Dsl.Functions.StringFunctions;

/// <summary>
/// A regular expression given to a Miller string function does not parse. mlr 6.24.0 stops with this
/// message on standard error and exit code 1, so the evaluator does the same when it catches it.
/// </summary>
public sealed class MillerRegexException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="MillerRegexException"/> class.</summary>
    public MillerRegexException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="MillerRegexException"/> class.</summary>
    /// <param name="message">mlr's message, such as <c>mlr: error parsing regexp: missing closing ): `(`</c>.</param>
    public MillerRegexException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="MillerRegexException"/> class.</summary>
    /// <param name="message">mlr's message.</param>
    /// <param name="innerException">The .NET parse error.</param>
    public MillerRegexException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
