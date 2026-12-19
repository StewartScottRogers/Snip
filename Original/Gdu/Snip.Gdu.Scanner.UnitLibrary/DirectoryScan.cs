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
        IReadOnlyList<ScanEntry>? entries = await ReadEntriesAsync(directory).ConfigureAwait(false);
        if (entries is null)
        {
            return directory;
        }

        foreach (DiskItem? child in await ScanChildrenAsync(entries).ConfigureAwait(false))
        {
            AddIfKept(directory, child);
        }

        return directory;
    }

    // Scans the entries files first, then directories, each in name order: one at a time when sequential, else all at once.
    private async Task<DiskItem?[]> ScanChildrenAsync(IReadOnlyList<ScanEntry> entries)
    {
        List<Task<DiskItem?>> children = [];
        foreach (ScanEntry child in entries.OrderBy(child => child.Kind == ScanEntryKind.Directory).ThenBy(child => child.Name, StringComparer.Ordinal))
        {
            Task<DiskItem?> scanned = sequential ? ScanChildAsync(child) : Task.Run(() => ScanChildAsync(child), cancellationToken);
            children.Add(scanned);
            await WaitWhenSequentialAsync(scanned).ConfigureAwait(false);
        }

        return await Task.WhenAll(children).ConfigureAwait(false);
    }

    // Reads the directory's entries under the gate, or marks it unreadable and gives null. As gdu 6.0.0 does (measured,
    // BL-131), a directory read with no entries is flagged empty before any filter, so one a filter empties is not.
    private async Task<IReadOnlyList<ScanEntry>?> ReadEntriesAsync(DiskDirectory directory)
    {
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            IReadOnlyList<ScanEntry> entries = fileSystem.ReadDirectory(directory.FullPath);
            directory.Flag = entries.Count == 0 ? DiskItemFlag.Empty : DiskItemFlag.None;
            return entries;
        }
        catch (DirectoryReadException failure)
        {
            directory.MarkUnreadable(failure.Message);
            return null;
        }
        finally
        {
            gate.Release();
        }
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
        return filter.IncludesFile(file) ? new DiskFile(child.Name, file) { SymlinkTarget = LinkTextOf(child) } : null;
    }

    // gdu keeps a listed link's own text, followed or not; a scanned root keeps none.
    private string LinkTextOf(ScanEntry child) =>
        child.Kind == ScanEntryKind.SymbolicLink ? fileSystem.ReadLinkText(child.FullPath) ?? string.Empty : string.Empty;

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
