namespace Snip.Gdu.Scanner;

/// <summary>
/// Takes an item out of the totals of the directories above it, as gdu's <c>removeFromTotals</c> does. A hard-linked
/// file stays on the disk while another of its links does: a link that was not counted takes no size with it, and
/// when the counted one goes, the next link left in the tree is counted instead.
/// </summary>
internal static class ItemRemovalTotals
{
    /// <summary>Subtracts an item, still in the tree, from the totals of its parent and every directory above.</summary>
    /// <param name="parent">The directory that holds the item.</param>
    /// <param name="removed">The item about to leave the tree.</param>
    public static void Subtract(DiskDirectory parent, DiskItem removed)
    {
        HashSet<DiskFile> removedLinks = [.. HardLinkedFilesIn(removed)];
        List<List<DiskFile>> linkGroups = removedLinks.Count == 0 ? [] : LinkGroupsHolding(removedLinks, parent.TreeTop);
        long sizeShare = IsUncountedLink(removed, linkGroups) ? 0 : 1;
        AddToChain(parent, -removed.ItemCount, -sizeShare * removed.ApparentSize, -sizeShare * removed.DiskUsage);
        linkGroups.ForEach(group => CountNextLink(group, removedLinks));
    }

    /// <summary>Adds to the totals of a directory and every directory above it.</summary>
    /// <param name="directory">The lowest directory to change.</param>
    /// <param name="itemCount">The items to add.</param>
    /// <param name="apparentSize">The apparent size to add.</param>
    /// <param name="diskUsage">The disk usage to add.</param>
    public static void AddToChain(DiskDirectory? directory, long itemCount, long apparentSize, long diskUsage)
    {
        for (DiskDirectory? current = directory; current is not null; current = current.Parent)
        {
            current.ItemCount += itemCount;
            current.ApparentSize += apparentSize;
            current.DiskUsage += diskUsage;
        }
    }

    private static bool IsUncountedLink(DiskItem removed, List<List<DiskFile>> linkGroups) =>
        removed is DiskFile file && linkGroups.Exists(group => group.IndexOf(file) > 0);

    // When the counted link, the first, is among the removed ones, the first one left is counted instead.
    private static void CountNextLink(List<DiskFile> group, HashSet<DiskFile> removedLinks)
    {
        if (removedLinks.Contains(group[0]) && group.Find(link => !removedLinks.Contains(link)) is DiskFile nowCounted)
        {
            AddToChain(nowCounted.Parent, 0, nowCounted.ApparentSize, nowCounted.DiskUsage);
        }
    }

    // Every link in the tree to each hard-linked file that loses one, the counted link first.
    private static List<List<DiskFile>> LinkGroupsHolding(HashSet<DiskFile> removedLinks, DiskDirectory treeTop) =>
        [.. HardLinkedFilesIn(treeTop).GroupBy(IdentityOf).Where(group => group.Any(removedLinks.Contains)).Select(group => group.ToList())];

    private static (ulong? Device, ulong? Inode) IdentityOf(DiskFile file) => (file.Device, file.Inode);

    // In the order the totals count them: depth first in child order.
    private static IEnumerable<DiskFile> HardLinkedFilesIn(DiskItem top)
    {
        Stack<DiskItem> pending = new([top]);
        while (pending.TryPop(out DiskItem? item))
        {
            if (item is DiskFile { IsHardLinked: true } file)
            {
                yield return file;
            }
            else if (item is DiskDirectory directory)
            {
                foreach (DiskItem child in directory.Children.Reverse())
                {
                    pending.Push(child);
                }
            }
        }
    }
}
