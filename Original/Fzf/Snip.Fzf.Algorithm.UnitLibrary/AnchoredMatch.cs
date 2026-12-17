namespace Snip.Fzf.Algorithm;

/// <summary>fzf's <c>PrefixMatch</c>, <c>SuffixMatch</c> and <c>EqualMatch</c>: the query anchored at the start, the end, or both, of the text with its surrounding white space trimmed.</summary>
internal static class AnchoredMatch
{
    /// <summary>Matches <paramref name="pattern"/> at the start of <paramref name="text"/>, after its leading white space unless the query starts with white space.</summary>
    /// <param name="text">The text's runes.</param>
    /// <param name="pattern">The folded query's runes.</param>
    /// <param name="settings">How the match runs.</param>
    /// <returns>The match, or <see langword="null"/>.</returns>
    public static MatchResult? Prefix(int[] text, int[] pattern, MatchSettings settings)
    {
        if (pattern.Length == 0)
        {
            return Result(0, 0, 0, settings);
        }

        int start = GoUnicode.IsSpace(pattern[0]) ? 0 : LeadingWhitespace(text);
        return text.Length - start < pattern.Length || !RunMatches(text, pattern, settings, start)
            ? null
            : Scored(text, pattern, settings, start);
    }

    /// <summary>Matches <paramref name="pattern"/> at the end of <paramref name="text"/>, before its trailing white space unless the query ends with white space.</summary>
    /// <param name="text">The text's runes.</param>
    /// <param name="pattern">The folded query's runes.</param>
    /// <param name="settings">How the match runs.</param>
    /// <returns>The match, or <see langword="null"/>.</returns>
    public static MatchResult? Suffix(int[] text, int[] pattern, MatchSettings settings)
    {
        int end = text.Length;
        if (pattern.Length == 0 || !GoUnicode.IsSpace(pattern[^1]))
        {
            end -= TrailingWhitespace(text);
        }

        if (pattern.Length == 0)
        {
            return Result(end, end, 0, settings);
        }

        int start = end - pattern.Length;
        return start < 0 || !RunMatches(text, pattern, settings, start) ? null : Scored(text, pattern, settings, start);
    }

    /// <summary>Matches when <paramref name="pattern"/> is the whole of <paramref name="text"/> with its surrounding white space trimmed.</summary>
    /// <param name="text">The text's runes.</param>
    /// <param name="pattern">The folded query's runes.</param>
    /// <param name="settings">How the match runs.</param>
    /// <returns>The match, or <see langword="null"/>; an empty query never matches.</returns>
    public static MatchResult? Equal(int[] text, int[] pattern, MatchSettings settings)
    {
        int length = pattern.Length;
        if (length == 0)
        {
            return null;
        }

        int start = GoUnicode.IsSpace(pattern[0]) ? 0 : LeadingWhitespace(text);
        int trailing = GoUnicode.IsSpace(pattern[^1]) ? 0 : TrailingWhitespace(text);
        if (text.Length - start - trailing != length || !EqualRunMatches(text, pattern, settings, start))
        {
            return null;
        }

        int boundaryWhite = settings.Scheme.BonusBoundaryWhite;
        int score = ((ScoringScheme.ScoreMatch + boundaryWhite) * length) + ((ScoringScheme.BonusFirstCharMultiplier - 1) * boundaryWhite);
        return Result(start, start + length, score, settings);
    }

    private static bool RunMatches(int[] text, int[] pattern, MatchSettings settings, int start)
    {
        for (int index = 0; index < pattern.Length; index++)
        {
            if (RuneFolding.FoldForAnchor(text[start + index], settings) != pattern[index])
            {
                return false;
            }
        }

        return true;
    }

    // fzf's EqualMatch normalises the query rune as well as the text rune.
    private static bool EqualRunMatches(int[] text, int[] pattern, MatchSettings settings, int start)
    {
        for (int index = 0; index < pattern.Length; index++)
        {
            int rune = settings.CaseSensitive ? text[start + index] : GoUnicode.ToLower(text[start + index]);
            int query = pattern[index];
            if (settings.Normalize)
            {
                (rune, query) = (LatinNormalization.NormalizeRune(rune), LatinNormalization.NormalizeRune(query));
            }

            if (rune != query)
            {
                return false;
            }
        }

        return true;
    }

    private static MatchResult Scored(int[] text, int[] pattern, MatchSettings settings, int start)
    {
        int end = start + pattern.Length;
        return Result(start, end, ScoreCalculator.Calculate(text, pattern, settings, start, end, null), settings);
    }

    private static MatchResult Result(int start, int end, int score, MatchSettings settings) =>
        new(start, end, score, settings.WithPositions ? [.. Enumerable.Range(start, end - start)] : null);

    private static int LeadingWhitespace(int[] text)
    {
        int count = 0;
        while (count < text.Length && GoUnicode.IsSpace(text[count]))
        {
            count++;
        }

        return count;
    }

    private static int TrailingWhitespace(int[] text)
    {
        int count = 0;
        while (count < text.Length && GoUnicode.IsSpace(text[text.Length - 1 - count]))
        {
            count++;
        }

        return count;
    }
}
