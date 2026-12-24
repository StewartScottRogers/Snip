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
        if (root is DiskDirectory { KeepsTotals: false } directory)
        {
            ComputeTree(directory, filteringFiles);
        }
    }

    // The directories being added up are kept on the heap, so a deep tree cannot use up the stack.
    private static void ComputeTree(DiskDirectory root, bool filteringFiles)
    {
        HashSet<(ulong? Device, ulong? Inode)> countedLinks = [];
        Stack<(DiskDirectory Directory, int Next)> open = new();
        Open(open, root);
        while (open.TryPop(out (DiskDirectory Directory, int Next) current))
        {
            if (current.Next == current.Directory.Children.Count)
            {
                Close(open, current.Directory, filteringFiles, countedLinks);
                continue;
            }

            open.Push((current.Directory, current.Next + 1));
            if (current.Directory.Children[current.Next] is DiskDirectory { KeepsTotals: false } child)
            {
                Open(open, child);
                continue;
            }

            AddChild(current.Directory, current.Directory.Children[current.Next], countedLinks);
        }
    }

    private static void Open(Stack<(DiskDirectory Directory, int Next)> open, DiskDirectory directory)
    {
        directory.ApparentSize = directory.OwnApparentSize;
        directory.DiskUsage = directory.OwnDiskUsage;
        directory.ItemCount = 1;
        open.Push((directory, 0));
    }

    // Every child is counted: the directory's totals are ready to add to the one that holds it.
    private static void Close(
        Stack<(DiskDirectory Directory, int Next)> open,
        DiskDirectory directory,
        bool filteringFiles,
        HashSet<(ulong? Device, ulong? Inode)> countedLinks)
    {
        ApplyEmptyDirectoryRule(directory, filteringFiles);
        if (open.TryPeek(out (DiskDirectory Directory, int Next) holder))
        {
            AddChild(holder.Directory, directory, countedLinks);
        }
    }

    // gdu's resolveDirStats: a directory with nothing counted in it, whether it was empty or could not be read, takes EmptyDirSize.
    // Under file filtering so does one holding only such directories.
    private static void ApplyEmptyDirectoryRule(DiskDirectory directory, bool filteringFiles)
    {
        if (directory.Children.Count == 0 && directory.ApparentSize == 0)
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

    private static void AddChild(DiskDirectory directory, DiskItem child, HashSet<(ulong? Device, ulong? Inode)> countedLinks)
    {
        MarkErrorBelow(directory, child);
        directory.ItemCount += child.ItemCount;
        directory.ModificationTime = child.ModificationTime > directory.ModificationTime ? child.ModificationTime : directory.ModificationTime;
        if (CountsSize(child, countedLinks))
        {
            directory.ApparentSize += child.ApparentSize;
            directory.DiskUsage += child.DiskUsage;
        }
    }

    private static bool CountsSize(DiskItem child, HashSet<(ulong? Device, ulong? Inode)> countedLinks) =>
        child is not DiskFile { IsHardLinked: true } file || countedLinks.Add((file.Device, file.Inode));

    private static void MarkErrorBelow(DiskDirectory directory, DiskItem child)
    {
        if (directory.Flag == DiskItemFlag.None && child is DiskDirectory && child.Flag is DiskItemFlag.ReadError or DiskItemFlag.ErrorBelow)
        {
            directory.Flag = DiskItemFlag.ErrorBelow;
        }
    }
}
