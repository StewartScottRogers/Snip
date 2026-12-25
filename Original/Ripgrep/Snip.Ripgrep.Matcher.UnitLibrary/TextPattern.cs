using System.Runtime.CompilerServices;
using Snip.Ripgrep.Matcher.Supplementary;

namespace Snip.Ripgrep.Matcher;

/// <summary>What a matcher searches texts of one kind with.</summary>
/// <param name="pattern">The compiled expression.</param>
/// <param name="standIns">What the expression has for characters past U+FFFF; null when the text is searched as it is.</param>
internal sealed class TextPattern(CompiledPattern pattern, SupplementaryStandIns? standIns = null)
{
    // A whole file is searched again after each match, and not written anew for it.
    private readonly ConditionalWeakTable<string, TextWithStandIns> wholeTexts = [];

    /// <summary>Whether anything in a text matches.</summary>
    /// <param name="text">The text.</param>
    /// <exception cref="PatternSearchException">The search took too long, or .NET failed.</exception>
    public bool IsMatch(string text) => pattern.IsMatch(standIns is null ? text : standIns.PutInto(text).Characters);

    /// <summary>
    /// Every match that starts at or after <paramref name="start"/>, leftmost first, found as it is asked for, without an empty match straight after another.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="start">Where the search starts.</param>
    /// <exception cref="PatternSearchException">A search took too long, or .NET failed.</exception>
    public IEnumerable<CapturedMatch> FindEach(string text, int start)
    {
        if (standIns is null)
        {
            return FindEachIn(text, start);
        }

        TextWithStandIns searched = standIns.PutInto(text);
        return FindEachIn(searched.Characters, searched.PlaceOf(start)).Select(searched.InOriginal);
    }

    /// <summary>The leftmost match at or after <paramref name="start"/>, found as if the text began there; null when there is none.</summary>
    /// <param name="text">The text, which is kept as long as the caller keeps it.</param>
    /// <param name="start">Where the search starts.</param>
    /// <exception cref="PatternSearchException">The search took too long, or .NET failed.</exception>
    public CapturedMatch? FindInRest(string text, int start)
    {
        if (standIns is null)
        {
            return pattern.FindInRest(text, start);
        }

        TextWithStandIns searched = wholeTexts.GetValue(text, standIns.PutInto);
        return pattern.FindInRest(searched.Characters, searched.PlaceOf(start)) is CapturedMatch match ? searched.InOriginal(match) : null;
    }

    private IEnumerable<CapturedMatch> FindEachIn(string text, int start)
    {
        for (CapturedMatch? match = pattern.FindInContext(text, start); match is not null; match = FindAfter(text, match.Span))
        {
            yield return match;
        }
    }

    /// <summary>
    /// The next match, which is never an empty one where <paramref name="previous"/> ended, so that every search moves on. After an empty match
    /// ripgrep searches from the next character on, which <c>\G</c> shows.
    /// </summary>
    private CapturedMatch? FindAfter(string text, MatchSpan previous)
    {
        int end = previous.Index + previous.Length;
        if (previous.Length > 0)
        {
            CapturedMatch? match = pattern.FindInContext(text, end);
            if (match is null || match.Span.Index + match.Span.Length > end)
            {
                return match;
            }
        }

        return end < text.Length ? pattern.FindInContext(text, end + LengthOfCharacter(text, end)) : null;
    }

    private static int LengthOfCharacter(string text, int index) => char.IsSurrogatePair(text, index) ? 2 : 1;
}
