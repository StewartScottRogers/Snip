using Snip.Fzf.Filter;
using Snip.Fzf.Query;
using Snip.Fzf.Session.Items;

namespace Snip.Fzf.Session.Matching;

/// <summary>One entry of the result list, as fzf 0.76.0's <c>Result</c> (<c>src/result.go</c>): the item, its rank and where the query matched it.</summary>
/// <param name="Item">The item.</param>
/// <param name="Rank">The item's rank points, which order it as the headless filter does (<see cref="FzfRanking.Compare"/>).</param>
/// <param name="Match">How the query matched the item, positions included; <see langword="null"/> when the query is empty.</param>
public sealed record FzfMatchedItem(FzfSessionItem Item, FzfRankedItem Rank, FzfQueryMatch? Match)
{
    /// <summary>Gets the item's position among every record read (fzf's <c>{n}</c>).</summary>
    public int Index => Item.Index;

    /// <summary>Gets the matched runes' indices in the item's match text, for the highlight; empty when the query is empty.</summary>
    public IReadOnlyList<int> Positions => Match?.Positions ?? [];

    /// <summary>Lists an item the empty query passes, with no rank points and no match.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The entry.</returns>
    public static FzfMatchedItem Unranked(FzfSessionItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return new FzfMatchedItem(item, new FzfRankedItem(item.FilterItem, []), null);
    }
}
