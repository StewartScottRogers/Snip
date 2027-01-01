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
    /// <param name="cancellationToken">Stops the matching.</param>
    /// <returns>The matches, in print order.</returns>
    public static IReadOnlyList<FzfFilterItem> Select(IReadOnlyList<FzfFilterItem> items, FzfQuery query, FzfFilterSettings settings, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(settings);
        int threads = ThreadsUsed(settings.Threads, Environment.ProcessorCount);
        List<FzfRankedItem> ranked = threads == 1
            ? RankInTurn(items, query, settings.Tiebreak, cancellationToken)
            : RankAtOnce(items, query, settings.Tiebreak, threads, cancellationToken);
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

    // No more than the processors there are, whatever is asked for: fzf makes a partition, and its buffers, for each one asked for.
    internal static int ThreadsUsed(int asked, int processors) => Math.Clamp(asked, 1, processors);

    private static List<FzfRankedItem> RankInTurn(IReadOnlyList<FzfFilterItem> items, FzfQuery query, IReadOnlyList<FzfTiebreak> tiebreak, CancellationToken cancellationToken)
    {
        List<FzfRankedItem> ranked = [];
        foreach (FzfFilterItem item in items)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (Rank(item, query, tiebreak) is FzfRankedItem match)
            {
                ranked.Add(match);
            }
        }

        return ranked;
    }

    private static List<FzfRankedItem> RankAtOnce(IReadOnlyList<FzfFilterItem> items, FzfQuery query, IReadOnlyList<FzfTiebreak> tiebreak, int threads, CancellationToken cancellationToken) =>
    [
        .. items.AsParallel()
            .AsOrdered()
            .WithDegreeOfParallelism(threads)
            .WithCancellation(cancellationToken)
            .Select(item => Rank(item, query, tiebreak))
            .OfType<FzfRankedItem>(),
    ];

    private static FzfRankedItem? Rank(FzfFilterItem item, FzfQuery query, IReadOnlyList<FzfTiebreak> tiebreak) =>
        query.Match(item.MatchText) is FzfQueryMatch match ? new FzfRankedItem(item, FzfRanking.Points(item.MatchText, match, tiebreak)) : null;

    // fzf's pattern.sortable: a query of only inverse terms (or none) leaves the matches in input order.
    private static bool IsSortable(FzfQuery query) => query.TermSets.Any(termSet => termSet.Any(term => !term.Inverse));
}
