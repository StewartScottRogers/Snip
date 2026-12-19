using Snip.Fzf.Filter;
using Snip.Fzf.Options;
using Snip.Fzf.Query;
using Snip.Fzf.Session.Items;

namespace Snip.Fzf.Session.Matching;

/// <summary>
/// One search over a list of items, a chunk at a time so the matcher can stop between chunks, as fzf 0.76.0's
/// <c>Matcher.scan</c> (<c>src/matcher.go</c>) and <c>Pattern.Match</c> (<c>src/pattern.go</c>) do; ranked with the
/// headless filter's <see cref="FzfRanking"/>, so both list the same matches in the same order.
/// </summary>
/// <param name="query">The parsed query, with positions on: the ranking needs where the best match begins.</param>
/// <param name="scope">The items to match, in input order.</param>
/// <param name="tiebreak">The tiebreak criteria after the score.</param>
internal sealed class FzfMatchScan(FzfQuery query, IReadOnlyList<FzfSessionItem> scope, IReadOnlyList<FzfTiebreak> tiebreak)
{
    /// <summary>How many items are matched between two chances to stop: fzf's <c>chunkSize</c>.</summary>
    public const int ChunkSize = 1000;

    private readonly List<FzfMatchedItem> matched = [];
    private int next;

    /// <summary>Gets a value indicating whether every item in scope has been matched.</summary>
    public bool IsComplete => next >= scope.Count;

    /// <summary>Gets the matches so far, in input order.</summary>
    public IReadOnlyList<FzfMatchedItem> Matched => matched;

    /// <summary>Matches the next chunk of items.</summary>
    public void ScanNextChunk()
    {
        int end = Math.Min(next + ChunkSize, scope.Count);
        for (int position = next; position < end; position++)
        {
            FzfSessionItem item = scope[position];
            FzfQueryMatch? match = query.Match(item.MatchText);
            if (match is not null)
            {
                matched.Add(new FzfMatchedItem(item, new FzfRankedItem(item.FilterItem, FzfRanking.Points(item.MatchText, match, tiebreak)), match));
            }
        }

        next = end;
    }

    /// <summary>
    /// Orders the matches as the list shows them: by rank when <paramref name="sort"/> is on and the query has a term
    /// that is not inverse (fzf's <c>sortable</c>), otherwise in input order; <paramref name="tac"/> reverses input order.
    /// </summary>
    /// <param name="sort">Whether ranking is on.</param>
    /// <param name="tac">Whether <c>--tac</c> is given.</param>
    /// <returns>The ordered matches and whether they are ranked.</returns>
    public (IReadOnlyList<FzfMatchedItem> Ordered, bool IsSorted) Order(bool sort, bool tac)
    {
        List<FzfMatchedItem> ordered = [.. matched];
        bool isSorted = sort && query.TermSets.Any(termSet => termSet.Any(term => !term.Inverse));
        if (isSorted)
        {
            ordered.Sort((left, right) => FzfRanking.Compare(left.Rank, right.Rank, tac));
        }
        else if (tac)
        {
            ordered.Reverse();
        }

        return (ordered, isSorted);
    }
}
