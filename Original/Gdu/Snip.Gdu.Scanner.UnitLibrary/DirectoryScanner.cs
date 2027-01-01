using Snip.Gdu.Scanner.Archives;
using Snip.Gdu.Scanner.ExclusiveUsage;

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
        return roots.Error is null
            ? await ScanEntriesAsync(roots.Entries, cancellationToken).ConfigureAwait(false)
            : new ScanOutcome(null, roots.Error, []);
    }

    /// <summary>
    /// Scans roots that may have changed since they were checked, as gdu does once its terminal UI runs: a root that is gone,
    /// or is no directory, is a directory that could not be read, and not an error.
    /// </summary>
    /// <param name="fullPaths">The roots' absolute paths, none inside another.</param>
    /// <param name="cancellationToken">Stops the scan.</param>
    /// <returns>The tree with gdu's warnings, never an error.</returns>
    public Task<ScanOutcome> ScanAsDirectoriesAsync(IReadOnlyList<string> fullPaths, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(fullPaths);
        return ScanEntriesAsync([.. fullPaths.Select(DirectoryEntryAt)], cancellationToken);
    }

    private ScanEntry DirectoryEntryAt(string fullPath)
    {
        ScanEntry? entry = ScanRoots.FollowedEntry(fullPath, _fileSystem);
        return entry is { Kind: ScanEntryKind.Directory }
            ? entry with { Name = fullPath }
            : new ScanEntry(fullPath, fullPath, ScanEntryKind.Directory, 0, 0, entry is null ? DateTimeOffset.MinValue : entry.ModificationTime);
    }

    private async Task<ScanOutcome> ScanEntriesAsync(IReadOnlyList<ScanEntry> roots, CancellationToken cancellationToken)
    {
        HashSet<string> skippedMounts = [.. _options.LeftOutMountPoints, .. _options.NoCross ? ScanRoots.MountPointsBelow([.. roots.Select(root => root.FullPath)], _fileSystem) : []];
        using SemaphoreSlim gate = new(_options.EffectiveCores(Environment.ProcessorCount));
        DirectoryScan scan = new(_fileSystem, _filter, _options.Sequential, _options.FollowSymlinks, _options.ShowAnnexedSize, skippedMounts, _options.NoCross || _options.LeaveOutOtherDevices, _options.Log, _options.Tally, _options.Findings, gate, cancellationToken);
        DiskItem root = roots.Count == 1
            ? await scan.ScanRootAsync(roots[0]).ConfigureAwait(false)
            : await ScanUnderVirtualTopAsync(scan, roots).ConfigureAwait(false);
        _options.Findings?.End();
        await MeasureFilesAsync(root, cancellationToken).ConfigureAwait(false);
        _options.Tally?.StartTotals();
        DiskUsageTotals.Compute(root, _filter.FiltersFiles);
        return new ScanOutcome(root, null, scan.Warnings);
    }

    // What needs the files themselves once they are found: archives first, as one shown by its contents keeps its disk usage.
    private async Task MeasureFilesAsync(DiskItem root, CancellationToken cancellationToken)
    {
        int filesAtOnce = _options.Sequential ? 1 : _options.EffectiveCores(Environment.ProcessorCount);
        if (_options.BrowseArchives)
        {
            await new ArchiveBrowser(_fileSystem, _options.OpenArchive, filesAtOnce, new ArchiveLimits()).BrowseAsync(root, _filter.Stopped, cancellationToken).ConfigureAwait(false);
        }

        if (_options.SharedUsageMeter is { } meter)
        {
            await new TreeUsageSplitting(_fileSystem, meter, filesAtOnce).ApplyAsync(root, cancellationToken).ConfigureAwait(false);
        }
    }

    // gdu scans every root of several as a directory: a file root becomes an unreadable directory, which keeps the blocks the file
    // takes. Windows tells gdu no block count, so there it has none.
    private async Task<DiskItem> ScanUnderVirtualTopAsync(DirectoryScan scan, IReadOnlyList<ScanEntry> roots)
    {
        DiskDirectory top = new(string.Empty, new ScanEntry(string.Empty, string.Empty, ScanEntryKind.Directory, 0, 0, DateTimeOffset.MinValue));
        foreach (ScanEntry root in roots)
        {
            ScanEntry asDirectory = root.Kind == ScanEntryKind.Directory ? root : root with { ApparentSize = 0, DiskUsage = _fileSystem.IsWindows ? 0 : root.DiskUsage };
            _options.Tally?.StartRoot();
            top.Add(await scan.ScanRootDirectoryAsync(root.Name, asDirectory).ConfigureAwait(false));
        }

        return top;
    }
}
