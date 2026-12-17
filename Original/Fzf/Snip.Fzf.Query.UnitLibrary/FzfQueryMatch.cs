namespace Snip.Fzf.Query;

/// <summary>A candidate's match against a whole query.</summary>
/// <param name="Score">The sum of every term set's score; an inverse term adds nothing.</param>
/// <param name="Offsets">One offset per term set, in the query's order; an inverse term's is (0, 0).</param>
/// <param name="Positions">The matched runes' indices in the candidate, term set by term set, in the order the algorithm gives them; <see langword="null"/> unless positions were asked for.</param>
public sealed record FzfQueryMatch(int Score, IReadOnlyList<FzfQueryOffset> Offsets, IReadOnlyList<int>? Positions);
