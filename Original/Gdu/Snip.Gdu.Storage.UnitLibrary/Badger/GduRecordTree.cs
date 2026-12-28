using Snip.Gdu.Scanner;
using Snip.UnixPaths;

namespace Snip.Gdu.Storage.Badger;

/// <summary>Turns a scanned tree into gdu's records, and records back into a tree. Both walk the tree on the heap, at any depth.</summary>
/// <param name="separator">The separator between names in a path.</param>
internal sealed class GduRecordTree(char separator)
{
    private const string ZipType = "ZipDirectory";
    private const string TarType = "TarDirectory";

    private static readonly Comparer<string> ByName = Comparer<string>.Create(PathBytes.Compare);

    /// <summary>The records of a tree's directories with their keys, each directory before what it holds.</summary>
    /// <param name="root">The scanned root, with its totals computed.</param>
    /// <param name="rootPath">The absolute path that was scanned.</param>
    public IEnumerable<(byte[] Key, byte[] Value)> Records(DiskDirectory root, string rootPath)
    {
        Stack<(DiskDirectory Directory, string Path)> pending = new([(root, rootPath)]);
        while (pending.TryPop(out (DiskDirectory Directory, string Path) next))
        {
            yield return (PathBytes.Of(next.Path), RecordOf(next.Directory).ToBytes());
            foreach (DiskDirectory child in next.Directory.Children.OfType<DiskDirectory>())
            {
                pending.Push((child, Join(next.Path, child.Name)));
            }
        }
    }

    /// <summary>Builds the tree under a root from the records below it.</summary>
    /// <param name="root">The root's record.</param>
    /// <param name="rootPath">The absolute path that was scanned.</param>
    /// <param name="find">The record under a path, or <see langword="null"/>.</param>
    /// <exception cref="BadgerCorruptException">A directory has no record, or a record names what no directory holds.</exception>
    public DiskDirectory Build(GduRecord root, string rootPath, Func<string, GduRecord?> find)
    {
        DiskDirectory top = DirectoryOf(rootPath, root, isRoot: true);
        Stack<(DiskDirectory Directory, string Path, GduRecord Record)> pending = new([(top, rootPath, root)]);
        while (pending.TryPop(out (DiskDirectory Directory, string Path, GduRecord Record) next))
        {
            foreach (GduRecordEntry entry in InListingOrder(next.Record.Entries))
            {
                if (!entry.IsDirectory)
                {
                    next.Directory.Add(FileOf(entry));
                    continue;
                }

                // Each path is longer than the one above, and no name comes twice, so no record is used twice.
                string path = Join(next.Path, entry.Name);
                GduRecord record = find(path) ?? throw new BadgerCorruptException($"the database holds no analysis of {path}");
                DiskDirectory child = DirectoryOf(entry.Name, record, isRoot: false);
                next.Directory.Add(child);
                pending.Push((child, path, record));
            }
        }

        return top;
    }

    // Files first, then directories, each by name, as a scanned tree has them.
    private IEnumerable<GduRecordEntry> InListingOrder(IReadOnlyList<GduRecordEntry> entries)
    {
        CheckNames(entries);
        return entries.OrderBy(entry => entry.IsDirectory).ThenBy(entry => entry.Name, ByName);
    }

    private void CheckNames(IReadOnlyList<GduRecordEntry> entries)
    {
        HashSet<string> names = new(StringComparer.Ordinal);
        if (!entries.All(entry => IsOneName(entry.Name) && names.Add(entry.Name)))
        {
            throw new BadgerCorruptException("a record holds a name no directory can");
        }
    }

    // A name that leads elsewhere would name another directory's record.
    private bool IsOneName(string name) => name is not ("" or "." or "..") && name.AsSpan().IndexOfAny('/', separator) < 0;

    private string Join(string path, string name) => path.EndsWith(separator) ? path + name : $"{path}{separator}{name}";

    private DiskDirectory DirectoryOf(string name, GduRecord record, bool isRoot)
    {
        ScanEntry entry = new(name, name, ScanEntryKind.Directory, 0, record.OwnUsage, record.Modified) { Device = record.Device };
        return new DiskDirectory(name, entry)
        {
            ApparentSize = record.Size,
            DiskUsage = record.Usage,
            ItemCount = record.ItemCount,
            Flag = record.Flag,
            KeepsTotals = record.Type.Length > 0,
            ParentPathSeparator = isRoot ? null : separator,
        };
    }

    private DiskFile FileOf(GduRecordEntry stored)
    {
        ScanEntryKind kind = stored.Flag == DiskItemFlag.NotRegular ? ScanEntryKind.Other : ScanEntryKind.RegularFile;
        ScanEntry entry = new(stored.Name, stored.Name, kind, stored.Size, stored.Usage, stored.Modified)
        {
            Inode = stored.Inode == 0 ? null : stored.Inode,
        };
        return new DiskFile(stored.Name, entry)
        {
            Flag = stored.Flag,
            SharedUsage = stored.SharedUsage,
            SymlinkTarget = stored.SymlinkTarget,
            ParentPathSeparator = separator,
        };
    }

    private static GduRecord RecordOf(DiskDirectory directory) => new()
    {
        Type = TypeOf(directory),
        Flag = directory.Flag,
        Size = directory.ApparentSize,
        Usage = directory.DiskUsage,
        OwnUsage = directory.OwnDiskUsage,
        ItemCount = directory.ItemCount,
        Modified = directory.ModificationTime,
        Device = directory.Device,
        Entries = [.. directory.Children.OrderBy(child => child.Name, ByName).Select(EntryOf)],
    };

    private static string TypeOf(DiskDirectory directory) => directory.Flag switch
    {
        DiskItemFlag.Zip => ZipType,
        DiskItemFlag.Tar => TarType,
        _ => string.Empty,
    };

    private static GduRecordEntry EntryOf(DiskItem item) => item is DiskFile file
        ? new GduRecordEntry
        {
            Name = file.Name,
            Flag = file.Flag,
            Size = file.ApparentSize,
            Usage = file.DiskUsage,
            SharedUsage = file.SharedUsage,
            Modified = file.ModificationTime,
            Inode = file.IsHardLinked || file.Flag == DiskItemFlag.HardLink ? file.Inode ?? 0 : 0,
            SymlinkTarget = file.SymlinkTarget,
        }
        : new GduRecordEntry { Name = item.Name, IsDirectory = true };
}
