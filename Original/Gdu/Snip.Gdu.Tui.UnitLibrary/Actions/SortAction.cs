using Snip.Gdu.Analysis;

namespace Snip.Gdu.Tui.Actions;

/// <summary>Sorts the listing and unmarks its items, or sorts the disks when they are shown; the same key again turns the order around.</summary>
/// <param name="key">What to sort by.</param>
internal sealed class SortAction(DiskSortKey key) : IKeyAction
{
    /// <inheritdoc/>
    public void Run(TuiSession session)
    {
        session.Browser.MarkedItems.Clear();
        session.Browser.SortBy(key);
        session.Disks?.SortBy(key);
    }
}
