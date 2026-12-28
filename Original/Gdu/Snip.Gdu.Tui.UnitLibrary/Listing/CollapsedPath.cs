using Snip.Gdu.Analysis;
using Snip.Gdu.Scanner;

namespace Snip.Gdu.Tui.Listing;

/// <summary>
/// A chain of directories that each hold nothing but the next one, which <c>--collapse-path</c> lists as one row (gdu's
/// <c>CollapsedPath</c>). It reads the scanned tree alone, never the disk, so no link is followed.
/// </summary>
/// <param name="First">The item of the listed directory the chain starts at, which is sorted, filtered and counted.</param>
/// <param name="Deepest">The last directory of the chain: what the row stands for, is marked, opened and deleted as.</param>
/// <param name="Label">The names of the chain, joined by the directory separator: <c>a/b/c</c>.</param>
internal sealed record CollapsedPath(DiskItem First, DiskDirectory Deepest, string Label)
{
    /// <summary>Gives the chain that starts at an item, or <see langword="null"/> when it is no directory holding one directory and nothing else.</summary>
    /// <param name="first">The item of the listed directory.</param>
    /// <param name="separator">The directory separator.</param>
    public static CollapsedPath? Of(DiskItem first, char separator)
    {
        List<DiskDirectory> chain = [];
        for (DiskDirectory? only = OnlyDirectoryIn(first); only is not null; only = OnlyDirectoryIn(only))
        {
            chain.Add(only);
        }

        return chain is [.., DiskDirectory deepest] ? new CollapsedPath(first, deepest, LabelOf(first, chain, separator)) : null;
    }

    private static DiskDirectory? OnlyDirectoryIn(DiskItem item) => item is DiskDirectory { Children: [DiskDirectory only] } ? only : null;

    // A scanned root under the top of several is named by its absolute path, which may end in the separator.
    private static string LabelOf(DiskItem first, List<DiskDirectory> chain, char separator)
    {
        string start = DiskItemOrder.IsVirtualTop(first.Parent!) ? first.FullPath : first.Name;
        string joint = start.EndsWith(separator) ? string.Empty : separator.ToString();
        return start + joint + string.Join(separator, chain.Select(directory => directory.Name));
    }

    /// <summary>
    /// Gives where the <c>/..</c> row of a directory leads (gdu's <c>findCollapsedParent</c>): the nearest directory above that
    /// holds more than one item, or the parent when none does; <see langword="null"/> at the top of a tree.
    /// </summary>
    /// <param name="listed">The directory listed.</param>
    public static DiskDirectory? ParentOf(DiskItem listed)
    {
        for (DiskDirectory? above = listed.Parent; above is not null; above = above.Parent)
        {
            if (above.Children.Count > 1)
            {
                return above;
            }
        }

        return listed.Parent;
    }
}
