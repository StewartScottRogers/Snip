namespace Snip.Fzf.Algorithm;

/// <summary>
/// fzf 0.76.0's match algorithms (fzf's <c>src/algo/algo.go</c>). Each scores one query term against one text and
/// returns fzf's start, end, score and positions, or <see langword="null"/> when the term does not match. The term is
/// given already folded as <see cref="MatchSettings"/> describes; indexes count Unicode scalar values (Go runes).
/// </summary>
public static class MatchAlgorithms
{
    /// <summary>fzf's default fuzzy match (v2), falling back to v1 for a long text or query as fzf does.</summary>
    /// <param name="text">The text.</param>
    /// <param name="pattern">The folded query term.</param>
    /// <param name="settings">How the match runs.</param>
    /// <returns>The match, or <see langword="null"/>.</returns>
    public static MatchResult? FuzzyMatchV2(string text, string pattern, MatchSettings settings) =>
        Algorithm.FuzzyMatchV2.Match(GoUnicode.ToRunes(text), GoUnicode.ToRunes(pattern), settings);

    /// <summary>fzf's v1 fuzzy match (<c>--algo=v1</c>): the first occurrence, shortened from its end.</summary>
    /// <param name="text">The text.</param>
    /// <param name="pattern">The folded query term.</param>
    /// <param name="settings">How the match runs.</param>
    /// <returns>The match, or <see langword="null"/>.</returns>
    public static MatchResult? FuzzyMatchV1(string text, string pattern, MatchSettings settings) =>
        Algorithm.FuzzyMatchV1.Match(GoUnicode.ToRunes(text), GoUnicode.ToRunes(pattern), settings);

    /// <summary>fzf's exact match (a <c>'</c> term, or <c>--exact</c>): the query as a contiguous run.</summary>
    /// <param name="text">The text.</param>
    /// <param name="pattern">The folded query term.</param>
    /// <param name="settings">How the match runs.</param>
    /// <returns>The match, or <see langword="null"/>.</returns>
    public static MatchResult? ExactMatch(string text, string pattern, MatchSettings settings) =>
        Algorithm.ExactMatch.Match(GoUnicode.ToRunes(text), GoUnicode.ToRunes(pattern), settings, boundaryCheck: false);

    /// <summary>fzf's exact boundary match (a <c>'term'</c> term): a contiguous run that starts and ends on word boundaries.</summary>
    /// <param name="text">The text.</param>
    /// <param name="pattern">The folded query term.</param>
    /// <param name="settings">How the match runs.</param>
    /// <returns>The match, or <see langword="null"/>.</returns>
    public static MatchResult? ExactMatchBoundary(string text, string pattern, MatchSettings settings) =>
        Algorithm.ExactMatch.Match(GoUnicode.ToRunes(text), GoUnicode.ToRunes(pattern), settings, boundaryCheck: true);

    /// <summary>fzf's prefix match (a <c>^</c> term).</summary>
    /// <param name="text">The text.</param>
    /// <param name="pattern">The folded query term.</param>
    /// <param name="settings">How the match runs.</param>
    /// <returns>The match, or <see langword="null"/>.</returns>
    public static MatchResult? PrefixMatch(string text, string pattern, MatchSettings settings) =>
        AnchoredMatch.Prefix(GoUnicode.ToRunes(text), GoUnicode.ToRunes(pattern), settings);

    /// <summary>fzf's suffix match (a <c>$</c> term).</summary>
    /// <param name="text">The text.</param>
    /// <param name="pattern">The folded query term.</param>
    /// <param name="settings">How the match runs.</param>
    /// <returns>The match, or <see langword="null"/>.</returns>
    public static MatchResult? SuffixMatch(string text, string pattern, MatchSettings settings) =>
        AnchoredMatch.Suffix(GoUnicode.ToRunes(text), GoUnicode.ToRunes(pattern), settings);

    /// <summary>fzf's equal match (a <c>^term$</c> term).</summary>
    /// <param name="text">The text.</param>
    /// <param name="pattern">The folded query term.</param>
    /// <param name="settings">How the match runs.</param>
    /// <returns>The match, or <see langword="null"/>.</returns>
    public static MatchResult? EqualMatch(string text, string pattern, MatchSettings settings) =>
        AnchoredMatch.Equal(GoUnicode.ToRunes(text), GoUnicode.ToRunes(pattern), settings);
}
