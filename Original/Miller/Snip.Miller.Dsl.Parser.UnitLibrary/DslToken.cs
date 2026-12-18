namespace Snip.Miller.Dsl.Parser;

/// <summary>
/// One token of a Miller DSL program: Miller's token type name, the source text it covers, and
/// where it starts, as Miller's lexer counts it (lines from 1; columns from 1, in UTF-8 bytes).
/// </summary>
/// <param name="Type">Miller's token type name, such as <c>field_name</c>, <c>op_plus</c> or <c>EOF</c>.</param>
/// <param name="Text">The source text of the token, exactly as written.</param>
/// <param name="Line">The line the token starts on, from 1.</param>
/// <param name="Column">The column the token starts at, from 1, counted in UTF-8 bytes.</param>
internal sealed record DslToken(string Type, string Text, int Line = 1, int Column = 1)
{
    /// <summary>The token type the lexer gives input it cannot read.</summary>
    public const string LexerErrorType = "lexer_error";

    /// <summary>The token type at the end of the program.</summary>
    public const string EndOfInputType = "EOF";
}
