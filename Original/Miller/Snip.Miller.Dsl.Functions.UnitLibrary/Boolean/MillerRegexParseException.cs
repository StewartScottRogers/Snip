namespace Snip.Miller.Dsl.Functions.BooleanFunctions;

/// <summary>
/// Thrown when a regular expression given to <c>=~</c> or <c>!=~</c> does not parse. mlr 6.24.0 then
/// writes <see cref="Exception.Message"/> and a newline to standard error and exits with status 1.
/// </summary>
public sealed class MillerRegexParseException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="MillerRegexParseException"/> class.</summary>
    public MillerRegexParseException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="MillerRegexParseException"/> class.</summary>
    /// <param name="message">Miller's error line, such as <c>mlr: error parsing regexp: missing closing ]: `[`</c>.</param>
    public MillerRegexParseException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="MillerRegexParseException"/> class.</summary>
    /// <param name="message">Miller's error line.</param>
    /// <param name="innerException">The .NET parse error behind it.</param>
    public MillerRegexParseException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
