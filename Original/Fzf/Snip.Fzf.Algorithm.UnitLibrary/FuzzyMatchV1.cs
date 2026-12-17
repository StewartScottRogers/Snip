namespace Snip.Fzf.Algorithm;

/// <summary>fzf's <c>FuzzyMatchV1</c>: finds the first occurrence of the query's characters in order, then shrinks it from the end backward.</summary>
internal static class FuzzyMatchV1
{
    /// <summary>Matches <paramref name="pattern"/> against <paramref name="text"/>.</summary>
    /// <param name="text">The text's runes.</param>
    /// <param name="pattern">The folded query's runes.</param>
    /// <param name="settings">How the match runs.</param>
    /// <returns>The match, or <see langword="null"/>.</returns>
    public static MatchResult? Match(int[] text, int[] pattern, MatchSettings settings)
    {
        if (pattern.Length == 0)
        {
            return new MatchResult(0, 0, 0, settings.WithPositions ? [] : null);
        }

        int end = ForwardEnd(text, pattern, settings);
        if (end < 0)
        {
            return null;
        }

        int start = BackwardStart(text, pattern, settings, end);
        if (!settings.Forward)
        {
            (start, end) = (text.Length - end, text.Length - start);
        }

        List<int>? positions = settings.WithPositions ? new List<int>(pattern.Length) : null;
        int score = ScoreCalculator.Calculate(text, pattern, settings, start, end, positions);
        return new MatchResult(start, end, score, positions);
    }

    /// <summary>Returns the index of a rune counted from the start, or from the end when the search runs backward.</summary>
    /// <param name="index">The index in search order.</param>
    /// <param name="length">The length of the sequence.</param>
    /// <param name="forward">Whether the search runs forward.</param>
    /// <returns>The index in the sequence.</returns>
    internal static int IndexAt(int index, int length, bool forward) => forward ? index : length - index - 1;

    private static int ForwardEnd(int[] text, int[] pattern, MatchSettings settings)
    {
        int patternIndex = 0;
        for (int index = 0; index < text.Length; index++)
        {
            int rune = RuneFolding.FoldForScan(text[IndexAt(index, text.Length, settings.Forward)], settings);
            if (rune == pattern[IndexAt(patternIndex, pattern.Length, settings.Forward)] && ++patternIndex == pattern.Length)
            {
                return index + 1;
            }
        }

        return -1;
    }

    private static int BackwardStart(int[] text, int[] pattern, MatchSettings settings, int end)
    {
        int patternIndex = pattern.Length - 1;
        int index = end - 1;
        while (true)
        {
            int rune = RuneFolding.FoldForScan(text[IndexAt(index, text.Length, settings.Forward)], settings);
            if (rune == pattern[IndexAt(patternIndex, pattern.Length, settings.Forward)] && --patternIndex < 0)
            {
                return index;
            }

            index--;
        }
    }
}
