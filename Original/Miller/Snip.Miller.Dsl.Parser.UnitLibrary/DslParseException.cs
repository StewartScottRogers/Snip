namespace Snip.Miller.Dsl.Parser;

/// <summary>
/// Thrown when a Miller DSL program cannot be parsed. <see cref="Exception.Message"/> is the text
/// mlr 6.24.0 writes to standard error for it: <c>mlr: cannot parse DSL expression.</c> and the
/// parse or lexer error line, each ending in a newline.
/// </summary>
public sealed class DslParseException : Exception
{
    /// <summary>The first line mlr writes for every program it cannot parse.</summary>
    public const string CannotParseLine = "mlr: cannot parse DSL expression.";

    /// <summary>Creates the exception from the error line that follows <see cref="CannotParseLine"/>.</summary>
    /// <param name="errorLine">The second line, such as <c>mlr: parse error: unexpected EOF ("")</c>.</param>
    public DslParseException(string errorLine)
        : base(CannotParseLine + "\n" + errorLine + "\n")
    {
        ErrorLine = errorLine;
    }

    /// <summary>The second line of the message, without its newline.</summary>
    public string ErrorLine { get; }

    /// <summary>Creates the exception for a token the grammar does not allow where it stands.</summary>
    /// <param name="token">The unexpected token.</param>
    /// <returns>The exception, with mlr's lexer error line when the token is input the lexer could not read.</returns>
    internal static DslParseException ForUnexpected(DslToken token)
    {
        return token.Type == DslToken.LexerErrorType
            ? new DslParseException("mlr: lexer error: lexer: unrecognized input " + GoStringQuoting.QuoteCharacter(token.Text))
            : new DslParseException("mlr: parse error: unexpected " + token.Type + " (" + GoStringQuoting.Quote(token.Text) + ")");
    }
}
