using System.Text.RegularExpressions;

namespace Snip.Miller.Formats.Abstractions;

/// <summary>Compiles and splits with a regular expression the way Miller's Go <c>regexp</c> package does.</summary>
internal static class GoRegex
{
    private const string ErrorPrefix = "mlr: error parsing regexp: ";

    /// <summary>Compiles a separator regular expression.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <returns>The regular expression; its groups capture nothing, so a split never returns them.</returns>
    /// <exception cref="MillerFormatException">The pattern does not parse; the message is Go's where Snip maps the error.</exception>
    public static Regex Compile(string pattern)
    {
        try
        {
            return new Regex(pattern, RegexOptions.ExplicitCapture | RegexOptions.CultureInvariant);
        }
        catch (RegexParseException exception)
        {
            throw new MillerFormatException(ErrorPrefix + DescribeError(pattern, exception), exception);
        }
    }

    /// <summary>Splits the text around the matches, as Go's <c>Regexp.Split</c> does: an empty match next to the previous match does not count, and a match at the very start gives a leading empty piece only when it is not empty.</summary>
    /// <param name="regex">The regular expression.</param>
    /// <param name="text">The text.</param>
    /// <param name="limit">The most pieces to return, or -1 for all of them.</param>
    /// <returns>The pieces.</returns>
    public static List<string> Split(Regex regex, string text, int limit)
    {
        List<string> pieces = [];
        int start = 0;
        int end = 0;
        foreach ((int matchStart, int matchEnd) in GoMatches(regex, text))
        {
            if (pieces.Count == limit - 1)
            {
                break;
            }

            end = matchStart;
            if (matchEnd != 0)
            {
                pieces.Add(text[start..end]);
            }

            start = matchEnd;
        }

        if (end != text.Length)
        {
            pieces.Add(text[start..]);
        }

        return pieces;
    }

    /// <summary>Gives the matches Go's <c>FindAllStringIndex</c> gives: an empty match right where the previous match ended does not count.</summary>
    private static IEnumerable<(int Start, int End)> GoMatches(Regex regex, string text)
    {
        int previousEnd = -1;
        for (Match match = regex.Match(text); match.Success; match = match.NextMatch())
        {
            if (match.Length > 0 || match.Index != previousEnd)
            {
                previousEnd = match.Index + match.Length;
                yield return (match.Index, previousEnd);
            }
        }
    }
    /// <summary>Gives Go's description of a pattern error, with the part of the pattern Go quotes.</summary>
    private static string DescribeError(string pattern, RegexParseException exception) => exception.Error switch
    {
        RegexParseError.UnterminatedBracket => $"missing closing ]: `{pattern[pattern.LastIndexOf('[')..]}`",
        RegexParseError.InsufficientClosingParentheses => $"missing closing ): `{pattern}`",
        RegexParseError.InsufficientOpeningParentheses => $"unexpected ): `{pattern}`",
        RegexParseError.QuantifierAfterNothing => $"missing argument to repetition operator: `{pattern[exception.Offset - 1]}`",
        _ => exception.Message,
    };
}
