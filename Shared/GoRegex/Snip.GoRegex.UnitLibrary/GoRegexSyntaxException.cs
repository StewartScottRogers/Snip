namespace Snip.GoRegex;

/// <summary>A pattern Go's <c>regexp/syntax</c> refuses; the message is Go's <c>Error()</c> text, <c>error parsing regexp: CODE: `EXPR`</c>.</summary>
public sealed class GoRegexSyntaxException : ArgumentException
{
    /// <summary>The <c>ErrorCode</c> text of a repetition with no operand, as in <c>*a</c>.</summary>
    public const string MissingRepeatArgument = "missing argument to repetition operator";

    /// <summary>The <c>ErrorCode</c> text of a repetition of a repetition, as in <c>a**</c>.</summary>
    public const string InvalidRepeatOperator = "invalid nested repetition operator";

    /// <summary>The <c>ErrorCode</c> text of a count above 1000, or a minimum above the maximum.</summary>
    public const string InvalidRepeatSize = "invalid repeat count";

    /// <summary>The <c>ErrorCode</c> text of an unclosed group.</summary>
    public const string MissingParenthesis = "missing closing )";

    /// <summary>The <c>ErrorCode</c> text of a <c>)</c> with no group to close.</summary>
    public const string UnexpectedParenthesis = "unexpected )";

    /// <summary>The <c>ErrorCode</c> text of an unclosed character class.</summary>
    public const string MissingBracket = "missing closing ]";

    /// <summary>The <c>ErrorCode</c> text of a reversed range or an unknown class name.</summary>
    public const string InvalidCharacterRange = "invalid character class range";

    /// <summary>The <c>ErrorCode</c> text of an escape RE2 does not know, backreferences among them.</summary>
    public const string InvalidEscape = "invalid escape sequence";

    /// <summary>The <c>ErrorCode</c> text of a backslash at the very end.</summary>
    public const string TrailingBackslash = "trailing backslash at end of expression";

    /// <summary>The <c>ErrorCode</c> text of a bad <c>(?P&lt;name&gt;</c> or <c>(?&lt;name&gt;</c>.</summary>
    public const string InvalidNamedCapture = "invalid named capture";

    /// <summary>The <c>ErrorCode</c> text of a <c>(?</c> group RE2 does not support, lookaround among them.</summary>
    public const string InvalidPerlOperator = "invalid or unsupported Perl syntax";

    /// <summary>The <c>ErrorCode</c> text of a pattern whose program would be over Go's size limit.</summary>
    public const string TooLarge = "expression too large";

    /// <summary>The <c>ErrorCode</c> text of a pattern that nests over 1000 deep.</summary>
    public const string TooDeep = "expression nests too deeply";

    /// <summary>Initializes a new instance of the <see cref="GoRegexSyntaxException"/> class.</summary>
    /// <param name="code">Go's <c>ErrorCode</c> text.</param>
    /// <param name="expression">The part of the pattern Go quotes.</param>
    public GoRegexSyntaxException(string code, string expression)
        : base($"error parsing regexp: {code}: `{expression}`")
    {
    }
}
