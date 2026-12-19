using Snip.Fzf.Filter;

namespace Snip.Fzf.Session.Items;

/// <summary>
/// A stable view of the item store at one moment (fzf 0.76.0's <c>ChunkList.Snapshot</c>): items appended after it
/// was taken are never seen through it, and a chunk is seen whole or not at all.
/// </summary>
/// <param name="Header">The <c>--header-lines</c> items read so far, in input order; never candidates.</param>
/// <param name="Candidates">
/// The items a query is matched against, in input order: every item after the header, only those among the last
/// <c>--tail</c> records read when it is given.
/// </param>
/// <param name="ReadCount">How many records had been read, header lines included.</param>
/// <param name="Settings">The settings the store was made with.</param>
public sealed record FzfItemSnapshot(IReadOnlyList<FzfSessionItem> Header, IReadOnlyList<FzfSessionItem> Candidates, int ReadCount, FzfFilterSettings Settings)
{
    /// <summary>
    /// Gets the items the list shows while the query is empty, in the order shown (reversed under <c>--tac</c>). As
    /// fzf's <c>PassMerger</c> does, it skips as many records as there are header lines from the first record
    /// <c>--tail</c> kept, so when <c>--tail</c> drops records the header lines still hide that many candidates.
    /// </summary>
    /// <returns>The listed items.</returns>
    public IEnumerable<FzfSessionItem> ListedWithoutQuery()
    {
        int firstKept = Settings.Tail is int tail ? Math.Max(0, ReadCount - tail) : 0;
        IEnumerable<FzfSessionItem> listed = Candidates.Where(item => item.Index - firstKept >= Settings.HeaderLines);
        return Settings.Tac ? listed.Reverse() : listed;
    }
}
