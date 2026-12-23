using Snip.Gdu.Analysis;
using Snip.Gdu.Scanner;
using Snip.Gdu.Tui.Loading;

namespace Snip.Gdu.Tui.Actions;

/// <summary>
/// Scans the listed directory again and lists what is there now, as gdu's <c>rescan</c>. The new scan takes the old one's
/// place in the tree when it ends, also when it was stopped: gdu then keeps what was found, not the old listing.
/// </summary>
internal sealed class RescanAction : IKeyAction
{
    /// <inheritdoc/>
    public void Run(TuiSession session)
    {
        if (session.Browser.Current is not DiskItem listed)
        {
            return;
        }

        ScanTreeLoad scan = session.Options.NewScan(PathsOf(listed, session.Options.DirectorySeparator));
        session.Scan(scan, result => PutInPlace(session, listed, scan, result));
    }

    // Over several roots, each is scanned, in the order gdu lists them by name.
    private static IReadOnlyList<string> PathsOf(DiskItem listed, char separator) =>
        DiskItemOrder.IsVirtualTop(listed)
            ? [.. new DiskItemOrder(separator).Sort(((DiskDirectory)listed).Children, DiskSortKey.Name, DiskSortOrder.Ascending).Select(root => root.FullPath)]
            : [listed.FullPath];

    private static void PutInPlace(TuiSession session, DiskItem listed, ScanTreeLoad scan, TreeLoadResult result)
    {
        if (result.Root is not DiskItem scanned)
        {
            session.List(result);
            return;
        }

        listed.Parent?.ReplaceWithNewScan(listed, scanned, scan.FiltersFiles);
        // A mark is never left on an item of the old listing.
        session.Browser.MarkedItems.Clear();
        session.Browser.ReplaceCurrent(scanned);
    }
}
