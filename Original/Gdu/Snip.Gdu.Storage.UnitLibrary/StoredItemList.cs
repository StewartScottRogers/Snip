using Snip.Gdu.Analysis;
using Snip.Gdu.Scanner;
using Snip.UnixPaths;

namespace Snip.Gdu.Storage;

/// <summary>Turns a scanned tree into the rows gdu stores for it.</summary>
internal sealed class StoredItemList
{
    private readonly List<StoredItem> _items = [];
    private readonly HashSet<(ulong? Device, ulong? Inode)> _countedLinks = [];
    private readonly bool _isStored;

    private StoredItemList(bool isStored) => _isStored = isStored;

    /// <summary>Lists the rows of a tree in id order.</summary>
    /// <param name="root">The scanned root, with its totals computed.</param>
    /// <param name="separator">The separator between names in a path.</param>
    /// <param name="isStored">Whether <see cref="StoredTree"/> built the tree: its sizes already tell which hard link is counted, and that need not be the first when gdu stored it.</param>
    public static IReadOnlyList<StoredItem> Of(DiskDirectory root, char separator, bool isStored = false)
    {
        StoredItemList list = new(isStored);
        list.AddTree(root, new DiskItemOrder(separator).BaseName(root));
        return list._items;
    }

    // The items still to add are kept on the heap, so a deep tree cannot use up the stack.
    private void AddTree(DiskDirectory root, string rootName)
    {
        Stack<(DiskItem Item, long? ParentId, string Name)> pending = new([(root, null, rootName)]);
        while (pending.TryPop(out (DiskItem Item, long? ParentId, string Name) next))
        {
            StoredItem stored = RowOf(next.Item, next.ParentId, next.Name);
            _items.Add(stored);
            if (next.Item is DiskDirectory directory)
            {
                foreach (DiskItem child in directory.Children.Reverse())
                {
                    pending.Push((child, stored.Id, child.Name));
                }
            }
        }
    }

    private StoredItem RowOf(DiskItem item, long? parentId, string name)
    {
        DiskFile? link = LinkOf(item);
        (long apparentSize, long diskUsage) = CountsSize(link) ? (item.ApparentSize, item.DiskUsage) : (0, 0);
        return new StoredItem(
            _items.Count + 1,
            parentId,
            WellFormed(name),
            item is DiskDirectory,
            apparentSize,
            diskUsage,
            item.ModificationTime.ToUnixTimeSeconds(),
            item.ItemCount,
            link?.Inode ?? 0,
            item.Flag);
    }

    // The file whose inode is stored: one with other hard links.
    private DiskFile? LinkOf(DiskItem item) => item is DiskFile file && (_isStored || file.IsHardLinked) ? file : null;

    // A file met through another hard link before is counted there, so in the order the totals were computed in.
    private bool CountsSize(DiskFile? link) => _isStored || link is null || _countedLinks.Add((link.Device, link.Inode));

    // A half of a surrogate pair, which Windows allows in a name, has no UTF-8 form and is stored as U+FFFD; the bytes of a name on Linux and macOS are kept.
    private static string WellFormed(string name) => PathBytes.TextOf(PathBytes.Of(name));
}
