using Snip.Gdu.Scanner;

namespace Snip.Gdu.Storage;

/// <summary>
/// Builds the tree gdu shows from its database. The database keeps no symbolic link's text, no fraction of a second and
/// only a directory's total disk usage, so its own is what its entries leave of that.
/// </summary>
/// <param name="items">Every row.</param>
/// <param name="separator">The separator between names in a path.</param>
internal sealed class StoredTree(IEnumerable<StoredItem> items, char separator)
{
    private readonly ILookup<long?, StoredItem> _byParent = items.Order(StoredItemOrder.Instance).ToLookup(item => item.ParentId);

    /// <summary>Builds the tree under the row without a parent.</summary>
    /// <param name="path">The scanned root's absolute path.</param>
    /// <returns>The tree, or <see langword="null"/> when no row is without a parent.</returns>
    public DiskDirectory? Build(string path)
    {
        if (_byParent[null].FirstOrDefault() is not StoredItem root)
        {
            return null;
        }

        // Each directory is listed after the one that holds it, so built in reverse. A loop, as a crafted database can nest any depth.
        List<StoredItem> directories = [root];
        for (int index = 0; index < directories.Count; index++)
        {
            directories.AddRange(_byParent[directories[index].Id].Where(child => child.IsDirectory));
        }

        Dictionary<long, DiskDirectory> built = [];
        foreach (StoredItem stored in Enumerable.Reverse(directories))
        {
            built[stored.Id] = BuildDirectory(stored, path, built);
        }

        return built[root.Id];
    }

    private DiskDirectory BuildDirectory(StoredItem stored, string rootPath, Dictionary<long, DiskDirectory> built)
    {
        bool isRoot = stored.ParentId is null;
        string name = isRoot ? rootPath : stored.Name;
        List<DiskItem> children = [.. _byParent[stored.Id].Select(child => child.IsDirectory ? built[child.Id] : (DiskItem)BuildFile(child))];
        // Wraps around as gdu's int64 does: a database can hold any sizes.
        long ownUsage = Math.Max(stored.DiskUsage - children.Aggregate(0L, (total, child) => total + child.DiskUsage), 0);
        DiskDirectory directory = new(name, new ScanEntry(name, name, ScanEntryKind.Directory, 0, ownUsage, TimeOf(stored)))
        {
            ApparentSize = stored.ApparentSize,
            DiskUsage = stored.DiskUsage,
            ItemCount = stored.ItemCount,
            Flag = stored.Flag,
            ParentPathSeparator = isRoot ? null : separator,
        };
        children.ForEach(directory.Add);
        return directory;
    }

    private DiskFile BuildFile(StoredItem stored)
    {
        ScanEntryKind kind = stored.Flag == DiskItemFlag.NotRegular ? ScanEntryKind.Other : ScanEntryKind.RegularFile;
        // Not marked as hard-linked: the stored sizes say which link is counted, and as in gdu a deleted one takes away only its own.
        ScanEntry entry = new(stored.Name, stored.Name, kind, stored.ApparentSize, stored.DiskUsage, TimeOf(stored))
        {
            Inode = stored.Inode == 0 ? null : stored.Inode,
        };
        return new DiskFile(stored.Name, entry) { ItemCount = stored.ItemCount, Flag = stored.Flag, ParentPathSeparator = separator };
    }

    private static DateTimeOffset TimeOf(StoredItem stored) =>
        DateTimeOffset.FromUnixTimeSeconds(Math.Clamp(stored.ModificationTime, DateTimeOffset.MinValue.ToUnixTimeSeconds(), DateTimeOffset.MaxValue.ToUnixTimeSeconds()));
}
