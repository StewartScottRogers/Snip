namespace Snip.Gdu.Scanner.ExclusiveUsage;

/// <summary>
/// gdu's <c>--exclusive-size</c> over a scanned tree: each regular file's disk usage becomes the bytes it alone uses. It
/// runs once archives are browsed, as gdu measures none it shows by its contents.
/// </summary>
/// <param name="fileSystem">The file system the tree was scanned from.</param>
/// <param name="meter">Measures a file.</param>
/// <param name="filesAtOnce">How many files are measured at once.</param>
internal sealed class TreeUsageSplitting(IScanFileSystem fileSystem, ISharedUsageMeter meter, int filesAtOnce)
{
    /// <summary>Measures every file of a tree. The tree's totals are to be computed afterwards.</summary>
    /// <param name="root">The scanned tree's root.</param>
    /// <param name="cancellationToken">Stops the measuring.</param>
    public Task ApplyAsync(DiskItem root, CancellationToken cancellationToken)
    {
        ParallelOptions parallel = new() { MaxDegreeOfParallelism = filesAtOnce, CancellationToken = cancellationToken };
        return Parallel.ForEachAsync(
            FindFiles(root),
            parallel,
            (file, _) =>
            {
                Apply(file);
                return ValueTask.CompletedTask;
            });
    }

    private static List<DiskFile> FindFiles(DiskItem root)
    {
        List<DiskFile> files = [];
        Stack<DiskItem> pending = new([root]);
        while (pending.TryPop(out DiskItem? item))
        {
            if (item is DiskFile file && MayShare(file))
            {
                files.Add(file);
            }

            foreach (DiskItem child in ScannedChildrenOf(item))
            {
                pending.Push(child);
            }
        }

        return files;
    }

    // A file without allocated blocks shares none.
    private static bool MayShare(DiskFile file) => file.IsRegular && file.DiskUsage != 0;

    // What a browsed archive holds is not on the disk.
    private static IReadOnlyList<DiskItem> ScannedChildrenOf(DiskItem item) =>
        item is DiskDirectory { KeepsTotals: false } directory ? directory.Children : [];

    // A followed link is listed at its own path; what is measured is the file it finally leads to.
    private void Apply(DiskFile file)
    {
        string path = fileSystem.GetLinkTarget(file.FullPath)?.FullPath ?? file.FullPath;
        if (meter.Measure(path, file.DiskUsage) is { } split)
        {
            file.DiskUsage = split.Exclusive;
            file.SharedUsage = split.Shared;
        }
    }
}
