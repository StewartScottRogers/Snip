namespace Snip.Csvkit.Sql.Lexing;

/// <summary>The kinds of token SQLite's tokenizer yields (sqlite.org <c>lang_keywords.html</c>, <c>lang_expr.html</c>, <c>lang_comment.html</c>).</summary>
public enum SqlTokenKind
{
    /// <summary>One of SQLite's 147 keywords, matched without regard to ASCII case (<c>lang_keywords.html</c>).</summary>
    Keyword,

    /// <summary>A bare name, or a name quoted with "double quotes", [brackets] or `grave accents` (<c>lang_keywords.html</c>).</summary>
    Identifier,

    /// <summary>A 'string' literal, a doubled '' standing for one quote (<c>lang_expr.html</c> section 3).</summary>
    String,

    /// <summary>A decimal numeric literal with no decimal point and no exponent (<c>lang_expr.html</c> section 3).</summary>
    Integer,

    /// <summary>A numeric literal with a decimal point or an exponent (<c>lang_expr.html</c> section 3).</summary>
    Real,

    /// <summary>A <c>0x</c> or <c>0X</c> hexadecimal integer literal (<c>lang_expr.html</c> section 3).</summary>
    HexInteger,

    /// <summary>A BLOB literal, <c>x'..'</c> or <c>X'..'</c> holding an even number of hexadecimal digits (<c>lang_expr.html</c> section 3).</summary>
    Blob,

    /// <summary>A parameter: <c>?</c>, <c>?NNN</c>, <c>:AAAA</c>, <c>@AAAA</c>, <c>#AAAA</c> or <c>$AAAA</c> (<c>lang_expr.html</c> section 4).</summary>
    Parameter,

    /// <summary>An operator from <c>lang_expr.html</c> section 2, such as <c>||</c>, <c>-&gt;&gt;</c>, <c>&lt;&gt;</c> or <c>~</c>.</summary>
    Operator,

    /// <summary>A parenthesis, comma, semicolon or the dot between qualified names.</summary>
    Punctuation,

    /// <summary>A <c>--</c> line comment or a <c>/* */</c> block comment (<c>lang_comment.html</c>).</summary>
    Comment,

    /// <summary>The end of the SQL text; the lexer yields it once the text is used up, and again on every later call.</summary>
    EndOfInput,
}
