namespace Snip.Miller.Dsl.Parser;

/// <summary>One token of a Miller DSL program: Miller's token type name and the source text it covers.</summary>
/// <param name="Type">Miller's token type name, such as <c>field_name</c>, <c>op_plus</c> or <c>EOF</c>.</param>
/// <param name="Text">The source text of the token, exactly as written.</param>
internal sealed record DslToken(string Type, string Text)
{
    /// <summary>The token type the lexer gives input it cannot read.</summary>
    public const string LexerErrorType = "lexer_error";

    /// <summary>The token type at the end of the program.</summary>
    public const string EndOfInputType = "EOF";
}
