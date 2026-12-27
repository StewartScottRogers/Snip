using System.Text.RegularExpressions;

namespace Snip.Fzf.Options;

/// <summary>Finds the matches of a <c>--delimiter</c> expression that fzf splits and strips at.</summary>
public static class FzfDelimiterMatches
{
    /// <summary>Gives the matches Go's <c>FindAllStringIndex</c> gives: an empty match right where the previous match ended does not count.</summary>
    /// <param name="pattern">The delimiter's expression.</param>
    /// <param name="text">The text to search.</param>
    /// <returns>The matches, first to last.</returns>
    public static IEnumerable<Match> FindAll(Regex pattern, string text)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        ArgumentNullException.ThrowIfNull(text);
        int previousEnd = -1;
        foreach (Match match in pattern.Matches(text))
        {
            if (match.Length > 0 || match.Index != previousEnd)
            {
                yield return match;
            }

            previousEnd = match.Index + match.Length;
        }
    }
}
