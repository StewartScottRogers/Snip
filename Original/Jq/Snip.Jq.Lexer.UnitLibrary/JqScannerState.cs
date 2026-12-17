namespace Snip.Jq.Lexer;

/// <summary>
/// The start conditions of jq's lexer: where the scanner is, which decides how a closing bracket or a quote reads.
/// </summary>
internal enum JqScannerState
{
    /// <summary>Top level: no bracket or string open (INITIAL).</summary>
    Initial,

    /// <summary>Inside <c>(</c> (IN_PAREN).</summary>
    Parenthesis,

    /// <summary>Inside <c>[</c> (IN_BRACKET).</summary>
    Bracket,

    /// <summary>Inside <c>{</c> (IN_BRACE).</summary>
    Brace,

    /// <summary>Inside a string's <c>\(</c> interpolation (IN_QQINTERP).</summary>
    Interpolation,

    /// <summary>Inside a string (IN_QQSTRING).</summary>
    String,
}
