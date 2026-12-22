namespace Snip.Fzf.Session.Matching;

/// <summary>
/// The result list of one search, as fzf 0.76.0's <c>Merger</c> (<c>src/merger.go</c>): never changed after it is made,
/// so the list and info line read it while the next search runs.
/// </summary>
/// <param name="Items">The matches in the order the list shows them.</param>
/// <param name="QueryText">The query the matches are for.</param>
/// <param name="TotalCount">How many items the empty query lists: the info line's total.</param>
/// <param name="IsSorted">Whether the matches are ranked; <see langword="false"/> for the empty query, <c>--no-sort</c> and a query of only inverse terms.</param>
/// <param name="IsFinal">Whether every record had been read when the search ran.</param>
/// <param name="Revision">The revision of the items searched.</param>
/// <param name="FirstKeptIndex">The index of the first item <c>--tail</c> still keeps; marks before it are dropped.</param>
public sealed record FzfMatchResult(IReadOnlyList<FzfMatchedItem> Items, string QueryText, int TotalCount, bool IsSorted, bool IsFinal, FzfRevision Revision, int FirstKeptIndex)
{
    /// <summary>Gets the result before any search has finished: nothing matched, nothing read.</summary>
    public static FzfMatchResult Empty { get; } = new([], string.Empty, 0, false, false, default, 0);

    /// <summary>Gets the matches among <see cref="Items"/> when those are every item listed (<c>--raw</c>), or <see langword="null"/> when <see cref="Items"/> are the matches.</summary>
    public FzfMatchResult? Matches { get; init; }

    /// <summary>Gets how many items are listed: the matches, unless <see cref="Matches"/> holds them.</summary>
    public int Count => Items.Count;

    /// <summary>
    /// Gets the entry <c>--track</c> starts from when the list was empty: the best match when ranked, otherwise the
    /// earliest item read (fzf's <c>Merger.First</c>); <see langword="null"/> when nothing matched.
    /// </summary>
    public FzfMatchedItem? First => Items.Count == 0 ? null : IsSorted ? Items[0] : Items.MinBy(item => item.Index);

    /// <summary>Finds where an item is in the list (fzf's <c>Merger.FindIndex</c>).</summary>
    /// <param name="itemIndex">The item's index among every record read.</param>
    /// <returns>The item's position in <see cref="Items"/>, or -1 when it did not match.</returns>
    public int FindIndex(int itemIndex)
    {
        for (int position = 0; position < Items.Count; position++)
        {
            if (Items[position].Index == itemIndex)
            {
                return position;
            }
        }

        return -1;
    }
}
