using System.Text.RegularExpressions;

namespace Snip.Ripgrep.Matcher;

/// <summary>
/// ripgrep 16.0.0's text for a <c>-P</c> pattern PCRE2 refuses, built from the error .NET raises for the
/// same joined pattern: PCRE2's reason and offset for the error kinds mapped, else .NET's message and
/// offset (ADR-0034).
/// </summary>
internal static class Pcre2ErrorText
{
    /// <summary>For each mapped .NET error kind: PCRE2's reason, and whether PCRE2's offset is the pattern's end rather than the character before .NET's offset.</summary>
    private static readonly Dictionary<RegexParseError, (string Reason, bool AtEnd)> Reasons = new()
    {
        [RegexParseError.InsufficientClosingParentheses] = ("missing closing parenthesis", true),
        [RegexParseError.UnterminatedBracket] = ("missing terminating ] for character class", true),
        [RegexParseError.InsufficientOpeningParentheses] = ("unmatched closing parenthesis", false),
        [RegexParseError.QuantifierAfterNothing] = ("quantifier does not follow a repeatable item", false),
        [RegexParseError.NestedQuantifiersNotParenthesized] = ("quantifier does not follow a repeatable item", false),
        [RegexParseError.ReversedCharacterRange] = ("range out of order in character class", false),
    };

    /// <summary>ripgrep's whole error text, ending in a line feed.</summary>
    /// <param name="joined">The joined pattern, each pattern wrapped as <c>(?:...)</c> and joined with <c>|</c>.</param>
    /// <param name="exception">What .NET raised for <paramref name="joined"/> after <see cref="CaptureGroups.TranslatePythonNames"/>.</param>
    public static string Describe(string joined, RegexParseException exception)
    {
        int raisedAt = CaptureGroups.OffsetBeforeTranslation(joined, exception.Offset);
        (string reason, int offset) = Reasons.TryGetValue(exception.Error, out (string Reason, bool AtEnd) mapped)
            ? (mapped.Reason, mapped.AtEnd ? joined.Length : raisedAt - 1)
            : (exception.Message, raisedAt);
        return $"rg: PCRE2: error compiling pattern at offset {offset}: {reason}\n";
    }
}
