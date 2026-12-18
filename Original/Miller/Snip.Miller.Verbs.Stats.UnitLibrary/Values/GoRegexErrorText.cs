using System.Text.RegularExpressions;

namespace Snip.Miller.Verbs.Stats.Values;

/// <summary>
/// Words a regex that does not compile as Go's <c>regexp/syntax</c> does, e.g.
/// <c>missing closing ): `(`</c>, for the parse errors .NET and Go share. Any other .NET complaint
/// is given in .NET's own words, as no Go text matches it.
/// </summary>
internal static class GoRegexErrorText
{
    private static readonly Dictionary<RegexParseError, Func<string, int, string>> Texts = new()
    {
        [RegexParseError.InsufficientClosingParentheses] = (pattern, _) => $"missing closing ): `{pattern}`",
        [RegexParseError.InsufficientOpeningParentheses] = (pattern, _) => $"unexpected ): `{pattern}`",
        [RegexParseError.UnterminatedBracket] = (pattern, _) => $"missing closing ]: `{pattern[pattern.LastIndexOf('[')..]}`",
        [RegexParseError.NestedQuantifiersNotParenthesized] = (pattern, offset) => $"invalid nested repetition operator: `{pattern[(offset - 2)..offset]}`",
        [RegexParseError.QuantifierAfterNothing] = (pattern, offset) => $"missing argument to repetition operator: `{pattern[(offset - 1)..offset]}`",
        [RegexParseError.UnescapedEndingBackslash] = (_, _) => "trailing backslash at end of expression: ``",
        [RegexParseError.UnrecognizedEscape] = (pattern, offset) => $"invalid escape sequence: `{pattern[(offset - 2)..offset]}`",
        [RegexParseError.ReversedCharacterRange] = (pattern, offset) => $"invalid character class range: `{pattern[(offset - 3)..offset]}`",
        [RegexParseError.InvalidGroupingConstruct] = (pattern, offset) => $"invalid or unsupported Perl syntax: `{pattern[pattern.LastIndexOf("(?", offset - 1, StringComparison.Ordinal)..offset]}`",
        [RegexParseError.UndefinedNumberedReference] = (pattern, offset) => $"invalid escape sequence: `{pattern[(offset - 2)..offset]}`",
    };

    /// <summary>Words a parse failure.</summary>
    /// <param name="pattern">The pattern as Go would see it, with any <c>(?i)</c> prefix.</param>
    /// <param name="exception">.NET's complaint.</param>
    /// <returns>The text after <c>error parsing regexp: </c>.</returns>
    public static string Of(string pattern, RegexParseException exception) =>
        Texts.TryGetValue(exception.Error, out Func<string, int, string>? text)
            ? text(pattern, exception.Offset)
            : exception.Message;
}
