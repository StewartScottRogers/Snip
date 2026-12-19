using Snip.Fzf.Options;
using Snip.Fzf.Query;

namespace Snip.Fzf.Filter;

/// <summary>Chooses and orders the matches, as fzf 0.76.0's matcher and merger do in filter mode.</summary>
public static class FzfMatchOrder
{
    /// <summary>
    /// Returns the candidates the query matches. They are ranked when sorting is on and the query has a term that is
    /// not inverse; otherwise they keep input order. <c>--tac</c> reverses input order and the final index tiebreak.
    /// </summary>
    /// <param name="items">The candidates, in input order.</param>
    /// <param name="query">The parsed query.</param>
    /// <param name="settings">The filter settings.</param>
    /// <returns>The matches, in print order.</returns>
    public static IReadOnlyList<FzfFilterItem> Select(IReadOnlyList<FzfFilterItem> items, FzfQuery query, FzfFilterSettings settings)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(settings);
        List<FzfRankedItem> ranked = Rank(items, query, settings.Tiebreak);
        if (settings.Sort && IsSortable(query))
        {
            ranked.Sort((left, right) => FzfRanking.Compare(left, right, settings.Tac));
        }
        else if (settings.Tac)
        {
            ranked.Reverse();
        }

        return [.. ranked.Select(rankedItem => rankedItem.Item)];
    }

    private static List<FzfRankedItem> Rank(IReadOnlyList<FzfFilterItem> items, FzfQuery query, IReadOnlyList<FzfTiebreak> tiebreak)
    {
        List<FzfRankedItem> ranked = [];
        foreach (FzfFilterItem item in items)
        {
            FzfQueryMatch? match = query.Match(item.MatchText);
            if (match is not null)
            {
                ranked.Add(new FzfRankedItem(item, FzfRanking.Points(item.MatchText, match, tiebreak)));
            }
        }

        return ranked;
    }

    // fzf's pattern.sortable: a query of only inverse terms (or none) leaves the matches in input order.
    private static bool IsSortable(FzfQuery query) => query.TermSets.Any(termSet => termSet.Any(term => !term.Inverse));
}
