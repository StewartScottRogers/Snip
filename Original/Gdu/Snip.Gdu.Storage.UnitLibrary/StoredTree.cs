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
        List<(StoredItem Stored, string Name, string Path)> directories = [(root, path, path)];
        for (int index = 0; index < directories.Count; index++)
        {
            (StoredItem holder, _, string holderPath) = directories[index];
            directories.AddRange(_byParent[holder.Id].Where(child => child.IsDirectory).Select(child => (child, child.Name, PathIn(holderPath, child))));
        }

        Dictionary<long, DiskDirectory> built = [];
        foreach ((StoredItem stored, string name, string directoryPath) in Enumerable.Reverse(directories))
        {
            built[stored.Id] = BuildDirectory(stored, name, directoryPath, built);
        }

        return built[root.Id];
    }

    private DiskDirectory BuildDirectory(StoredItem stored, string name, string path, Dictionary<long, DiskDirectory> built)
    {
        List<DiskItem> children = [.. _byParent[stored.Id].Select(child => child.IsDirectory ? built[child.Id] : (DiskItem)BuildFile(child, PathIn(path, child)))];
        long ownUsage = Math.Max(stored.DiskUsage - children.Sum(child => child.DiskUsage), 0);
        DiskDirectory directory = new(name, new ScanEntry(name, path, ScanEntryKind.Directory, 0, ownUsage, TimeOf(stored)))
        {
            ApparentSize = stored.ApparentSize,
            DiskUsage = stored.DiskUsage,
            ItemCount = stored.ItemCount,
            Flag = stored.Flag,
        };
        children.ForEach(directory.Add);
        return directory;
    }

    private string PathIn(string directory, StoredItem child) =>
        directory.EndsWith(separator) ? directory + child.Name : directory + separator + child.Name;

    private static DiskFile BuildFile(StoredItem stored, string path)
    {
        ScanEntryKind kind = stored.Flag == DiskItemFlag.NotRegular ? ScanEntryKind.Other : ScanEntryKind.RegularFile;
        ScanEntry entry = new(stored.Name, path, kind, stored.ApparentSize, stored.DiskUsage, TimeOf(stored))
        {
            Inode = stored.Inode == 0 ? null : stored.Inode,
            LinkCount = stored.Inode == 0 ? 1 : 2,
        };
        return new DiskFile(stored.Name, entry) { ItemCount = stored.ItemCount, Flag = stored.Flag };
    }

    private static DateTimeOffset TimeOf(StoredItem stored) =>
        DateTimeOffset.FromUnixTimeSeconds(Math.Clamp(stored.ModificationTime, DateTimeOffset.MinValue.ToUnixTimeSeconds(), DateTimeOffset.MaxValue.ToUnixTimeSeconds()));
}
