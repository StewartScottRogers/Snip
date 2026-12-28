using Snip.Gdu.Analysis;
using Snip.Gdu.Scanner;

namespace Snip.Gdu.Report.Json;

/// <summary>
/// The largest files of a tree by apparent size under the directories that lead to them (gdu's <c>topDir</c>): files
/// join largest first, each directory where its first file joins, and totals count only what is kept.
/// </summary>
internal sealed class JsonExportTopFiles : JsonExportShape
{
    private readonly Dictionary<DiskDirectory, KeptDirectory> _kept = [];

    /// <summary>Initializes a new instance of the <see cref="JsonExportTopFiles"/> class.</summary>
    /// <param name="root">The scanned root directory.</param>
    /// <param name="count">How many files to keep, at least 1.</param>
    /// <param name="separator">The separator between names in a scanned path.</param>
    /// <param name="cancellationToken">Stops the look for the files.</param>
    public JsonExportTopFiles(DiskDirectory root, int count, char separator, CancellationToken cancellationToken)
    {
        KeptDirectory keptRoot = new();
        _kept.Add(root, keptRoot);
        ListingOptions largestFiles = new() { Top = count, ShowApparentSize = true, DirectorySeparator = separator };
        foreach (ListingEntry file in DiskListingSelector.Select(root, largestFiles, cancellationToken).Entries)
        {
            Keep(file.Item.Parent!).Children.Add(file.Item);
        }

        AddUp(keptRoot);
    }

    /// <inheritdoc/>
    internal override JsonExportedDirectory Cut(DiskDirectory directory, int depth)
    {
        KeptDirectory kept = _kept[directory];
        long apparentSize = kept.Children.Count == 0 ? DiskDirectory.EmptyDirectoryApparentSize : kept.ApparentSize;
        return new JsonExportedDirectory(0, apparentSize, kept.DiskUsage, kept.ItemCount, kept.Children);
    }

    // Keeps a directory and every one above it that no file needed before.
    private KeptDirectory Keep(DiskDirectory directory)
    {
        Stack<DiskDirectory> missing = new();
        KeptDirectory? holder;
        while (!_kept.TryGetValue(directory, out holder))
        {
            missing.Push(directory);
            directory = directory.Parent!;
        }

        while (missing.TryPop(out DiskDirectory? next))
        {
            holder.Children.Add(next);
            holder = new KeptDirectory();
            _kept.Add(next, holder);
        }

        return holder;
    }

    // Depth first in the export's order, which decides which link of a hard-linked file is the one counted. The
    // directories being added up are kept on the heap, so a deep tree cannot use up the stack.
    private void AddUp(KeptDirectory root)
    {
        HashSet<(ulong? Device, ulong? Inode)> countedLinks = [];
        Stack<(KeptDirectory Directory, int Next)> open = new([(root, 0)]);
        while (open.TryPop(out (KeptDirectory Directory, int Next) current))
        {
            if (current.Next == current.Directory.Children.Count)
            {
                AddToHolder(open, current.Directory);
                continue;
            }

            open.Push((current.Directory, current.Next + 1));
            if (current.Directory.Children[current.Next] is DiskDirectory child)
            {
                open.Push((_kept[child], 0));
                continue;
            }

            current.Directory.AddFile((DiskFile)current.Directory.Children[current.Next], countedLinks);
        }
    }

    private static void AddToHolder(Stack<(KeptDirectory Directory, int Next)> open, KeptDirectory directory)
    {
        if (open.TryPeek(out (KeptDirectory Directory, int Next) holder))
        {
            holder.Directory.Add(directory.ItemCount, directory.ApparentSize, directory.DiskUsage);
        }
    }

    private sealed class KeptDirectory
    {
        public List<DiskItem> Children { get; } = [];

        public long ApparentSize { get; private set; }

        public long DiskUsage { get; private set; }

        public long ItemCount { get; private set; } = 1;

        public void AddFile(DiskFile file, HashSet<(ulong? Device, ulong? Inode)> countedLinks)
        {
            bool counts = !file.IsHardLinked || countedLinks.Add((file.Device, file.Inode));
            Add(1, counts ? file.ApparentSize : 0, counts ? file.DiskUsage : 0);
        }

        public void Add(long itemCount, long apparentSize, long diskUsage)
        {
            ItemCount += itemCount;
            ApparentSize += apparentSize;
            DiskUsage += diskUsage;
        }
    }
}
