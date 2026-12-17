namespace Snip.Fzf.Filter;

/// <summary>A matching candidate with its rank points, smaller first: the score's, then one per tiebreak.</summary>
/// <param name="Item">The candidate.</param>
/// <param name="Points">The rank points, in criterion order.</param>
internal sealed record FzfRankedItem(FzfFilterItem Item, IReadOnlyList<ushort> Points);
