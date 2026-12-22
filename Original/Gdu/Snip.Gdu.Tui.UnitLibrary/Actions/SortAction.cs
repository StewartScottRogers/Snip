using Snip.Gdu.Analysis;

namespace Snip.Gdu.Tui.Actions;

/// <summary>Sorts the listing; the same key again turns the order around.</summary>
/// <param name="key">What to sort by.</param>
internal sealed class SortAction(DiskSortKey key) : IKeyAction
{
    /// <inheritdoc/>
    public void Run(TuiSession session) => session.Browser.SortBy(key);
}
