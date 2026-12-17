namespace Snip.Jq.Lexer;

/// <summary>
/// The tokens of a jq program and its first lexical error.
/// </summary>
public sealed class JqLexResult
{
    private readonly byte[] source;

    /// <summary>
    /// Builds the result of tokenising a program.
    /// </summary>
    /// <param name="source">The program's UTF-8 bytes.</param>
    /// <param name="tokens">The tokens, ending with <see cref="JqTokenKind.EndOfFile"/>.</param>
    /// <param name="endsInsideString">Whether the program ended inside a string or one of its interpolations.</param>
    public JqLexResult(byte[] source, IReadOnlyList<JqToken> tokens, bool endsInsideString)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(tokens);
        this.source = source;
        Tokens = tokens;
        EndsInsideString = endsInsideString;
        LexicalError = FindFirstError();
    }

    /// <summary>Gets the tokens, ending with <see cref="JqTokenKind.EndOfFile"/>.</summary>
    public IReadOnlyList<JqToken> Tokens { get; }

    /// <summary>Gets a value indicating whether the program ended inside a string, an unterminated string.</summary>
    public bool EndsInsideString { get; }

    /// <summary>
    /// Gets the first lexical error: an invalid character, a run of escapes jq cannot decode, or an unterminated
    /// string; <see langword="null"/> when there is none.
    /// </summary>
    public JqLexicalError? LexicalError { get; }

    /// <summary>
    /// Finds the line and column of a byte offset in the program.
    /// </summary>
    /// <param name="offset">The byte offset.</param>
    /// <returns>The offset's line and column.</returns>
    public JqSourceLocation Locate(int offset) => JqSourceLocation.Locate(source, offset);

    private JqLexicalError? FindFirstError()
    {
        foreach (JqToken token in Tokens)
        {
            string? message = ErrorMessageOf(token);
            if (message is not null)
            {
                return new JqLexicalError(message, token.Start, token.End, Locate(token.Start));
            }
        }

        return null;
    }

    private string? ErrorMessageOf(JqToken token) => token.Kind switch
    {
        JqTokenKind.InvalidCharacter => "syntax error, unexpected INVALID_CHARACTER",
        JqTokenKind.StringText => token.EscapeError,
        JqTokenKind.EndOfFile when EndsInsideString => "syntax error, unexpected end of file",
        _ => null,
    };
}
