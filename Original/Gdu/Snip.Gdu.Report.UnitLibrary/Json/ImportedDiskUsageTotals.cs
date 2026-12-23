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
    // The directories being added up are kept on the heap, so a deep export cannot use up the stack.
    public static void Compute(DiskDirectory root)
    {
        HashSet<(ulong? Device, ulong? Inode)> countedLinks = [];
        Stack<(DiskDirectory Directory, int Next)> open = new();
        Open(open, root);
        while (open.TryPop(out (DiskDirectory Directory, int Next) current))
        {
            if (current.Next == current.Directory.Children.Count)
            {
                AddToHolder(open, current.Directory);
                continue;
            }

            open.Push((current.Directory, current.Next + 1));
            if (current.Directory.Children[current.Next] is DiskDirectory child)
            {
                Open(open, child);
                continue;
            }

            AddFile(current.Directory, (DiskFile)current.Directory.Children[current.Next], countedLinks);
        }
    }

    // A directory that keeps its totals has no entries, so it is added to its holder as it is.
    private static void Open(Stack<(DiskDirectory Directory, int Next)> open, DiskDirectory directory)
    {
        if (!directory.KeepsTotals)
        {
            directory.ApparentSize = directory.Children.Count == 0 ? DiskDirectory.EmptyDirectoryApparentSize : 0;
            directory.DiskUsage = directory.OwnDiskUsage;
            directory.ItemCount = 1;
        }

        open.Push((directory, 0));
    }

    private static void AddToHolder(Stack<(DiskDirectory Directory, int Next)> open, DiskDirectory directory)
    {
        if (open.TryPeek(out (DiskDirectory Directory, int Next) holder))
        {
            Add(holder.Directory, directory, countsSize: true);
            MarkErrorBelow(holder.Directory, directory);
        }
    }

    private static void AddFile(DiskDirectory directory, DiskFile file, HashSet<(ulong? Device, ulong? Inode)> countedLinks) =>
        Add(directory, file, file.Inode is null || countedLinks.Add((file.Device, file.Inode)));

    private static void Add(DiskDirectory directory, DiskItem child, bool countsSize)
    {
        directory.ApparentSize += countsSize ? child.ApparentSize : 0;
        directory.DiskUsage += countsSize ? child.DiskUsage : 0;
        directory.ItemCount += child.ItemCount;
        directory.ModificationTime = child.ModificationTime > directory.ModificationTime ? child.ModificationTime : directory.ModificationTime;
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
