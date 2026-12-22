namespace Snip.Gdu.Scanner;

/// <summary>Adds up a scanned tree's sizes, item counts and modification times as gdu's <c>UpdateStats</c> does.</summary>
public static class DiskUsageTotals
{
    /// <summary>
    /// Computes every directory's totals, depth first in child order, counting each hard-linked file once. Computing them
    /// again after a change starts from the modification times and flags the directories have, as gdu does.
    /// </summary>
    /// <param name="root">The tree's root.</param>
    /// <param name="filteringFiles">Whether the scan filtered files (<see cref="IScanFilter.FiltersFiles"/>): then a directory holding only empty directories counts as empty too, as gdu's <c>resolveDirStats</c> does.</param>
    public static void Compute(DiskItem root, bool filteringFiles)
    {
        if (root is DiskDirectory directory)
        {
            Compute(directory, filteringFiles, []);
        }
    }

    private static void Compute(DiskDirectory directory, bool filteringFiles, HashSet<(ulong? Device, ulong? Inode)> countedLinks)
    {
        if (directory.KeepsTotals)
        {
            return;
        }

        directory.ApparentSize = directory.OwnApparentSize;
        directory.DiskUsage = directory.OwnDiskUsage;
        directory.ItemCount = 1;
        foreach (DiskItem child in directory.Children)
        {
            if (child is DiskDirectory childDirectory)
            {
                Compute(childDirectory, filteringFiles, countedLinks);
                MarkErrorBelow(directory, childDirectory);
            }

            AddChild(directory, child, CountsSize(child, countedLinks));
        }

        ApplyEmptyDirectoryRule(directory, filteringFiles);
    }

    // gdu's resolveDirStats: an empty directory, or under file filtering one holding only empty directories, takes EmptyDirSize.
    private static void ApplyEmptyDirectoryRule(DiskDirectory directory, bool filteringFiles)
    {
        bool emptyAndRead = directory.Children.Count == 0 && directory.ReadError is null;
        if (emptyAndRead && directory.ApparentSize == 0)
        {
            directory.ApparentSize = DiskDirectory.EmptyDirectoryApparentSize;
        }

        if (filteringFiles && HoldsOnlyEmptyDirectories(directory))
        {
            directory.ItemCount = 1;
            directory.ApparentSize += DiskDirectory.EmptyDirectoryApparentSize;
        }
    }

    // gdu's onlyEmptyDirs: some entries, every one a directory that counts as a single item.
    private static bool HoldsOnlyEmptyDirectories(DiskDirectory directory) =>
        directory.Children.Count > 0 && directory.Children.All(child => child is DiskDirectory { ItemCount: 1 });

    private static void AddChild(DiskDirectory directory, DiskItem child, bool countsSize)
    {
        directory.ItemCount += child.ItemCount;
        directory.ModificationTime = child.ModificationTime > directory.ModificationTime ? child.ModificationTime : directory.ModificationTime;
        if (countsSize)
        {
            directory.ApparentSize += child.ApparentSize;
            directory.DiskUsage += child.DiskUsage;
        }
    }

    private static bool CountsSize(DiskItem child, HashSet<(ulong? Device, ulong? Inode)> countedLinks) =>
        child is not DiskFile { IsHardLinked: true } file || countedLinks.Add((file.Device, file.Inode));

    private static void MarkErrorBelow(DiskDirectory directory, DiskDirectory child)
    {
        if (directory.Flag == DiskItemFlag.None && child.Flag is DiskItemFlag.ReadError or DiskItemFlag.ErrorBelow)
        {
            directory.Flag = DiskItemFlag.ErrorBelow;
        }
    }
}
