using Snip.Gdu.Scanner;

namespace Snip.Gdu.Report.Json;

/// <summary>
/// Totals an imported tree as gdu's import does (Dir.UpdateStats): a directory's size is its entries' sizes, its disk
/// usage theirs plus its own, a directory without entries is 512 bytes and one item, its time is the latest of its
/// own and its entries', a hard-linked file counts once per device and inode, and a directory an error lies below
/// is flagged '.'. A directory the export kept whole without its entries keeps the totals it was written with.
/// </summary>
internal static class ImportedDiskUsageTotals
{
    public static void Compute(DiskDirectory root) => Compute(root, []);

    private static void Compute(DiskDirectory directory, HashSet<(ulong? Device, ulong? Inode)> countedLinks)
    {
        if (directory.KeepsTotals)
        {
            return;
        }

        long apparentSize = directory.Children.Count == 0 ? DiskDirectory.EmptyDirectoryApparentSize : 0;
        long diskUsage = directory.OwnDiskUsage;
        long itemCount = 1;
        foreach (DiskItem child in directory.Children)
        {
            long share = TotalChild(directory, child, countedLinks) ? 1 : 0;
            apparentSize += share * child.ApparentSize;
            diskUsage += share * child.DiskUsage;
            itemCount += child.ItemCount;
            directory.ModificationTime = Later(directory.ModificationTime, child.ModificationTime);
        }

        directory.ApparentSize = apparentSize;
        directory.DiskUsage = diskUsage;
        directory.ItemCount = itemCount;
    }

    private static DateTimeOffset Later(DateTimeOffset first, DateTimeOffset second) => second > first ? second : first;

    private static bool TotalChild(DiskDirectory directory, DiskItem child, HashSet<(ulong? Device, ulong? Inode)> countedLinks)
    {
        if (child is DiskFile file)
        {
            return file.Inode is null || countedLinks.Add((file.Device, file.Inode));
        }

        DiskDirectory childDirectory = (DiskDirectory)child;
        Compute(childDirectory, countedLinks);
        MarkErrorBelow(directory, childDirectory);
        return true;
    }

    private static void MarkErrorBelow(DiskDirectory directory, DiskDirectory child)
    {
        bool errorBelow = child.Flag is DiskItemFlag.ReadError or DiskItemFlag.ErrorBelow;
        if (errorBelow && directory.Flag != DiskItemFlag.ReadError)
        {
            directory.Flag = DiskItemFlag.ErrorBelow;
        }
    }
}
