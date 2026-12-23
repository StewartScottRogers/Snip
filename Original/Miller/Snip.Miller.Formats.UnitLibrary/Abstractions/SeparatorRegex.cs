using System.Text.RegularExpressions;
using Snip.GoRegex;

namespace Snip.Miller.Formats.Abstractions;

/// <summary>Compiles and splits with a regular expression the way Miller's Go <c>regexp</c> package does.</summary>
public static class SeparatorRegex
{
    /// <summary>Compiles a separator regular expression.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <returns>The regular expression.</returns>
    /// <exception cref="MillerFormatException">Go refuses the pattern; the message is mlr's.</exception>
    public static Regex Compile(string pattern)
    {
        try
        {
            return new CompiledGoRegex(pattern, GoRegexVersion.Go126);
        }
        catch (GoRegexSyntaxException exception)
        {
            throw new MillerFormatException("mlr: " + exception.Message, exception);
        }
    }

    /// <summary>Splits the text around the matches, as Go's <c>Regexp.Split</c> does: an empty match next to the previous match does not count, and a match at the very start gives a leading empty piece only when it is not empty.</summary>
    /// <param name="regex">The regular expression.</param>
    /// <param name="text">The text.</param>
    /// <param name="limit">The most pieces to return, or -1 for all of them.</param>
    /// <returns>The pieces.</returns>
    internal static List<string> Split(Regex regex, string text, int limit)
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
}
