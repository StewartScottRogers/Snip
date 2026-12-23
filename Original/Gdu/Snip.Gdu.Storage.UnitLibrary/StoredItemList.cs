using System.Text;
using Snip.Gdu.Analysis;
using Snip.Gdu.Scanner;

namespace Snip.Gdu.Storage;

/// <summary>Turns a scanned tree into the rows gdu stores for it.</summary>
internal sealed class StoredItemList
{
    private readonly List<StoredItem> _items = [];
    private readonly HashSet<(ulong? Device, ulong? Inode)> _countedLinks = [];

    private StoredItemList()
    {
    }

    /// <summary>Lists the rows of a tree in id order.</summary>
    /// <param name="root">The scanned root, with its totals computed.</param>
    /// <param name="separator">The separator between names in a path.</param>
    public static IReadOnlyList<StoredItem> Of(DiskDirectory root, char separator)
    {
        StoredItemList list = new();
        list.Add(root, null, new DiskItemOrder(separator).BaseName(root));
        return list._items;
    }

    private void Add(DiskItem item, long? parentId, string name)
    {
        StoredItem stored = RowOf(item, parentId, name);
        _items.Add(stored);
        if (item is DiskDirectory directory)
        {
            foreach (DiskItem child in directory.Children)
            {
                Add(child, stored.Id, child.Name);
            }
        }
    }

    private StoredItem RowOf(DiskItem item, long? parentId, string name)
    {
        // A file met through another hard link before is counted there, so in the order the totals were computed in.
        DiskFile? link = item is DiskFile { IsHardLinked: true } file ? file : null;
        bool counts = link is null || _countedLinks.Add((link.Device, link.Inode));
        (long apparentSize, long diskUsage) = counts ? (item.ApparentSize, item.DiskUsage) : (0, 0);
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

    // A half of a surrogate pair, which Windows allows in a name, has no UTF-8 form and is stored as U+FFFD.
    private static string WellFormed(string name) => Encoding.UTF8.GetString(Encoding.UTF8.GetBytes(name));
}
