using Snip.Gdu.Analysis;
using Snip.Gdu.Scanner;

namespace Snip.Gdu.Tui.Loading;

/// <summary>
/// Scans the directory above the top of the tree and lists it in the tree's place (<c>browse-parent-dirs</c>, gdu's
/// <c>analyzeParentOfTopDir</c>). The new tree's scanned root is that directory, so what was the root can then be deleted.
/// </summary>
internal static class ParentDirectoryLoad
{
    /// <summary>
    /// Starts the scan, unless there is no directory above: before there is a tree, at the root of a file system, over the top of
    /// several roots, in a browsed archive, and above a path of an imported report that depends on the working directory.
    /// </summary>
    /// <param name="session">The UI, whose listing is at the top of its tree.</param>
    public static void Start(TuiSession session)
    {
        if (PathAbove(session.Browser.Current, session.Browser.ListsArchive, session.Options.DirectorySeparator) is string parent)
        {
            session.Scan(session.NewScan([parent]), result => ListInPlace(session, result));
        }
    }

    // The path's own names decide, as with Go's filepath.Dir: no link is resolved. A drive or a share has nothing above it.
    private static string? PathAbove(DiskItem? top, bool isOfArchive, char separator)
    {
        if (top is null || isOfArchive || DiskItemOrder.IsVirtualTop(top) || !Path.IsPathRooted(top.FullPath))
        {
            return null;
        }

        string path = top.FullPath.TrimEnd(separator);
        int root = Path.GetPathRoot(top.FullPath)!.Length;
        return path.Length <= root ? null : path[..Math.Max(path.LastIndexOf(separator), root)];
    }

    // As in gdu, what the user chose stays: the order, the filters, the marks and the ignored rows' places.
    private static void ListInPlace(TuiSession session, TreeLoadResult result)
    {
        if (result.Root is null)
        {
            session.List(result);
            return;
        }

        session.ListsEarlierRun = false;
        session.Browser.ReplaceTree(result.Root);
    }
}
