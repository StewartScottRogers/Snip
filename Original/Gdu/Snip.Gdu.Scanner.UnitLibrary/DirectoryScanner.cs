namespace Snip.Gdu.Scanner;

/// <summary>Scans one or more roots into a tree of items, as gdu's parallel and sequential analyzers do.</summary>
public sealed class DirectoryScanner
{
    private readonly IScanFileSystem _fileSystem;
    private readonly IScanFilter _filter;
    private readonly ScanOptions _options;

    /// <summary>Initializes a new instance of the <see cref="DirectoryScanner"/> class.</summary>
    /// <param name="fileSystem">The file system to read.</param>
    /// <param name="filter">Which entries to keep.</param>
    /// <param name="options">gdu's scan options.</param>
    public DirectoryScanner(IScanFileSystem fileSystem, IScanFilter filter, ScanOptions options)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(filter);
        ArgumentNullException.ThrowIfNull(options);
        _fileSystem = fileSystem;
        _filter = filter;
        _options = options;
    }

    /// <summary>Checks the roots, scans them, and adds up the tree's totals.</summary>
    /// <param name="paths">The paths as given on the command line.</param>
    /// <param name="cancellationToken">Stops the scan.</param>
    /// <returns>The tree with gdu's warnings, or the error that stopped the scan.</returns>
    public async Task<ScanOutcome> ScanAsync(IReadOnlyList<string> paths, CancellationToken cancellationToken)
    {
        ScanRoots roots = ScanRoots.Resolve(paths, _fileSystem);
        if (roots.Error is not null)
        {
            return new ScanOutcome(null, roots.Error, []);
        }

        HashSet<string> skippedMounts = _options.NoCross ? NestedMountPoints(roots.Entries) : [];
        using SemaphoreSlim gate = new(_options.EffectiveCores(Environment.ProcessorCount));
        DirectoryScan scan = new(_fileSystem, _filter, _options.Sequential, _options.FollowSymlinks, skippedMounts, gate, cancellationToken);
        DiskItem root = roots.Entries.Count == 1
            ? await scan.ScanRootAsync(roots.Entries[0]).ConfigureAwait(false)
            : await ScanUnderVirtualTopAsync(scan, roots.Entries).ConfigureAwait(false);
        DiskUsageTotals.Compute(root, _filter.FiltersFiles);
        return new ScanOutcome(root, null, CollectWarnings(root));
    }

    // gdu scans every root of several as a directory: a file root becomes an unreadable directory of 0 bytes.
    private static async Task<DiskItem> ScanUnderVirtualTopAsync(DirectoryScan scan, IReadOnlyList<ScanEntry> roots)
    {
        DiskDirectory top = new(string.Empty, new ScanEntry(string.Empty, string.Empty, ScanEntryKind.Directory, 0, 0, DateTimeOffset.MinValue));
        foreach (ScanEntry root in roots)
        {
            ScanEntry asDirectory = root.Kind == ScanEntryKind.Directory ? root : root with { ApparentSize = 0, DiskUsage = 0 };
            top.Add(await scan.ScanDirectoryAsync(root.Name, asDirectory).ConfigureAwait(false));
        }

        return top;
    }

    private HashSet<string> NestedMountPoints(IReadOnlyList<ScanEntry> roots) =>
        [.. _fileSystem.GetMountPoints().Where(mount => roots.Any(root => ScanRoots.IsNested(mount, root.FullPath, _fileSystem.DirectorySeparator)))];

    private static List<string> CollectWarnings(DiskItem root)
    {
        List<string> warnings = [];
        Stack<DiskItem> pending = new([root]);
        while (pending.TryPop(out DiskItem? item))
        {
            if (item is DiskDirectory directory)
            {
                AddWarning(warnings, directory);
                foreach (DiskItem child in directory.Children.Reverse())
                {
                    pending.Push(child);
                }
            }
        }

        return warnings;
    }

    private static void AddWarning(List<string> warnings, DiskDirectory directory)
    {
        if (directory.ReadError is not null)
        {
            warnings.Add(GoErrorText.CannotReadDirectory(directory.FullPath, directory.ReadError));
        }
    }
}
