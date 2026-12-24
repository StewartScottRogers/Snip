using System.Text.RegularExpressions;

namespace Snip.Miller.Dsl.Functions.BooleanFunctions;

/// <summary>
/// Miller's <c>=~</c> and <c>!=~</c>, as mlr 6.24.0 gives them (<c>BIF_string_matches_regexp</c> in
/// <c>pkg/bifs/regex.go</c>, <c>RegexCompiledMatchWithCaptures</c> in <c>pkg/lib/regex.go</c>). They return
/// the captures to the caller; keeping them for <c>"\1"</c> in later statements is the evaluator's.
/// </summary>
public static class RegexMatchFunctions
{
    private const int CaptureCount = 10;

    /// <summary>Gives <c>s =~ r</c>: whether <paramref name="input"/>'s text matches the regex, with its captures.</summary>
    /// <param name="input">The value to match; a map or array matches against its multi-line JSON text.</param>
    /// <param name="regex">
    /// The regex, a string. A regex the program writes as a literal arrives with its quotes
    /// (<c>"a.*b"</c> or <c>"a.*b"i</c>); a computed one may use Miller's quotes and slashes too (<see cref="MillerRegex"/>).
    /// </param>
    /// <returns>
    /// True or false with the captures; an absent, error or JSON null operand passed through (input first); an
    /// error when the regex is not a string.
    /// </returns>
    /// <exception cref="MillerRegexParseException">The regex does not parse.</exception>
    public static MillerRegexMatchResult Match(MillerValue input, MillerValue regex)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(regex);
        MillerValue? unmatched = UnmatchedValue(input, regex);
        if (unmatched is not null)
        {
            return new(unmatched, null);
        }

        Match match = MillerRegex.Compile(regex.OutputText).Match(MillerValueString.Of(input));
        return new(MillerValue.FromBoolean(match.Success), CapturesOf(match));
    }

    /// <summary>Gives <c>s !=~ r</c>: the negation of <see cref="Match"/>, with the same captures.</summary>
    /// <param name="input">The value to match.</param>
    /// <param name="regex">The regex, a string.</param>
    /// <returns>True or false with the captures; an absent, error or JSON null operand passed through; an error when the regex is not a string.</returns>
    /// <exception cref="MillerRegexParseException">The regex does not parse.</exception>
    public static MillerRegexMatchResult DoesNotMatch(MillerValue input, MillerValue regex)
    {
        MillerRegexMatchResult result = Match(input, regex);
        return result.Value.Kind == MillerValueKind.Boolean
            ? result with { Value = MillerValue.FromBoolean(!result.Value.BooleanValue) }
            : result;
    }

    /// <summary>Gives the value when no match is tried: an absent, error or JSON null operand, input first, or an error for a regex that is not a string.</summary>
    private static MillerValue? UnmatchedValue(MillerValue input, MillerValue regex)
    {
        if (IsNotLegit(input))
        {
            return input;
        }

        if (IsNotLegit(regex))
        {
            return regex;
        }

        return regex.Kind is MillerValueKind.String or MillerValueKind.Empty ? null : MillerError.NeededType("=~", regex, "string");
    }

    private static bool IsNotLegit(MillerValue value) => value.Kind is MillerValueKind.Absent or MillerValueKind.Error or MillerValueKind.Null;

    private static string[] CapturesOf(Match match)
    {
        string[] captures = new string[CaptureCount];
        Array.Fill(captures, string.Empty);
        if (match.Success)
        {
            for (int index = Math.Min(CaptureCount, match.Groups.Count) - 1; index >= 0; index--)
            {
                captures[index] = match.Groups[index].Value;
            }
        }

        return captures;
    }
}
