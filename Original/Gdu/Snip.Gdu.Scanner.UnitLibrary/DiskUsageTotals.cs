namespace Snip.Gdu.Scanner;

/// <summary>Adds up a scanned tree's sizes, item counts and modification times as gdu's <c>UpdateStats</c> does.</summary>
public static class DiskUsageTotals
{
    /// <summary>Computes every directory's totals, depth first in child order, counting each hard-linked file once.</summary>
    /// <param name="root">The tree's root.</param>
    public static void Compute(DiskItem root)
    {
        if (root is DiskDirectory directory)
        {
            Compute(directory, []);
        }
    }

    private static void Compute(DiskDirectory directory, HashSet<(ulong? Device, ulong? Inode)> countedLinks)
    {
        directory.ApparentSize = directory.OwnApparentSize;
        directory.DiskUsage = directory.OwnDiskUsage;
        directory.ItemCount = 1;
        directory.ModificationTime = directory.OwnModificationTime;
        foreach (DiskItem child in directory.Children)
        {
            if (child is DiskDirectory childDirectory)
            {
                Compute(childDirectory, countedLinks);
                MarkErrorBelow(directory, childDirectory);
            }

            AddChild(directory, child, CountsSize(child, countedLinks));
        }

        bool emptyAndRead = directory.Children.Count == 0 && directory.ReadError is null;
        if (emptyAndRead && directory.ApparentSize == 0)
        {
            directory.ApparentSize = DiskDirectory.EmptyDirectoryApparentSize;
        }
    }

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
