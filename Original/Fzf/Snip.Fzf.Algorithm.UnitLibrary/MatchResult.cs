namespace Snip.Fzf.Algorithm;

/// <summary>A match of a query term in a text, as fzf's algorithms return it.</summary>
/// <param name="Start">The index of the first matched rune, in runes.</param>
/// <param name="End">The index after the last matched rune, in runes.</param>
/// <param name="Score">fzf's score: higher ranks first.</param>
/// <param name="Positions">The matched rune indexes in ascending order, or <see langword="null"/> when positions were not asked for.</param>
public sealed record MatchResult(int Start, int End, int Score, IReadOnlyList<int>? Positions);
