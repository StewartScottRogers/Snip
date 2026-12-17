namespace Snip.Gdu.Scanner;

/// <summary>One scan's walk: reads each directory through the seam, in parallel unless sequential, keeping files first, then directories, each in name order, as gdu lists them.</summary>
internal sealed class DirectoryScan(
    IScanFileSystem fileSystem,
    IScanFilter filter,
    bool sequential,
    bool followSymlinks,
    HashSet<string> skippedMounts,
    SemaphoreSlim gate,
    CancellationToken cancellationToken)
{
    /// <summary>Scans the only root: a file root is the tree; a directory root is walked.</summary>
    public async Task<DiskItem> ScanRootAsync(ScanEntry root) =>
        root.Kind == ScanEntryKind.Directory
            ? await ScanDirectoryAsync(root.Name, root).ConfigureAwait(false)
            : new DiskFile(root.Name, root);

    /// <summary>Scans a directory and everything kept below it.</summary>
    public async Task<DiskItem> ScanDirectoryAsync(string name, ScanEntry entry)
    {
        DiskDirectory directory = new(name, entry);
        IReadOnlyList<ScanEntry> entries;
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            entries = fileSystem.ReadDirectory(entry.FullPath);
        }
        catch (DirectoryReadException failure)
        {
            directory.MarkUnreadable(failure.Message);
            return directory;
        }
        finally
        {
            gate.Release();
        }

        List<Task<DiskItem?>> children = [];
        foreach (ScanEntry child in entries.OrderBy(child => child.Kind == ScanEntryKind.Directory).ThenBy(child => child.Name, StringComparer.Ordinal))
        {
            Task<DiskItem?> scanned = sequential ? ScanChildAsync(child) : Task.Run(() => ScanChildAsync(child), cancellationToken);
            children.Add(scanned);
            await WaitWhenSequentialAsync(scanned).ConfigureAwait(false);
        }

        foreach (DiskItem? child in await Task.WhenAll(children).ConfigureAwait(false))
        {
            AddIfKept(directory, child);
        }

        return directory;
    }

    private async Task WaitWhenSequentialAsync(Task<DiskItem?> scanned)
    {
        if (sequential)
        {
            await scanned.ConfigureAwait(false);
        }
    }

    private void AddIfKept(DiskDirectory directory, DiskItem? child)
    {
        if (child is not null && !IsHiddenForHoldingNoFile(child))
        {
            directory.Add(child);
        }
    }

    // gdu's --min-size hides a directory with no kept file at any depth, unless it could not be read;
    // directories are added after their own children, so one holding nothing kept has no children.
    private bool IsHiddenForHoldingNoFile(DiskItem child) =>
        child is DiskDirectory { Children.Count: 0, ReadError: null } && filter.HidesDirectoriesWithoutFiles;

    private async Task<DiskItem?> ScanChildAsync(ScanEntry child)
    {
        if (child.Kind == ScanEntryKind.Directory)
        {
            bool kept = !skippedMounts.Contains(child.FullPath) && filter.IncludesDirectory(child);
            return kept ? await ScanDirectoryAsync(child.Name, child).ConfigureAwait(false) : null;
        }

        ScanEntry file = Follow(child);
        return filter.IncludesFile(file) ? new DiskFile(child.Name, file) : null;
    }

    private ScanEntry Follow(ScanEntry child)
    {
        if (!followSymlinks || child.Kind != ScanEntryKind.SymbolicLink)
        {
            return child;
        }

        ScanEntry? target = fileSystem.GetLinkTarget(child.FullPath);
        return target is null || target.Kind == ScanEntryKind.Directory ? child : target with { Name = child.Name, FullPath = child.FullPath };
    }
}
