using System.Collections.Concurrent;
using Snip.Gdu.Scanner.Annex;
using Snip.UnixPaths;

namespace Snip.Gdu.Scanner;

/// <summary>One scan's walk: reads each directory through the seam, in parallel unless sequential, keeping files first, then directories, each in name order, as gdu lists them.</summary>
internal sealed class DirectoryScan(
    IScanFileSystem fileSystem,
    IScanFilter filter,
    bool sequential,
    bool followSymlinks,
    bool showAnnexedSize,
    HashSet<string> skippedMounts,
    bool leaveOutOtherDevices,
    IScanLog? log,
    ScanTally? tally,
    ScanFindings? findings,
    SemaphoreSlim gate,
    CancellationToken cancellationToken)
{
    /// <summary>The order gdu lists names in: by their bytes.</summary>
    internal static readonly Comparer<string> ByBytes = Comparer<string>.Create(PathBytes.Compare);

    private readonly ConcurrentBag<(string Path, string Line)> _unread = [];

    /// <summary>Gets the lines gdu prints for each directory or entry the scan could not read, in path order.</summary>
    public IReadOnlyList<string> Warnings => [.. _unread.OrderBy(unread => unread.Path, StringComparer.Ordinal).Select(unread => unread.Line)];

    /// <summary>Scans the only root: a file root is the tree; a directory root is walked.</summary>
    public async Task<DiskItem> ScanRootAsync(ScanEntry root) =>
        root.Kind == ScanEntryKind.Directory
            ? await ScanRootDirectoryAsync(root.Name, root).ConfigureAwait(false)
            : new DiskFile(root.Name, root);

    /// <summary>Scans a root's directory and everything kept below it; what it finds is reported while it runs.</summary>
    public Task<DiskItem> ScanRootDirectoryAsync(string name, ScanEntry entry)
    {
        DiskDirectory directory = new(name, entry);
        findings?.Begin(directory, entry);
        return ScanDirectoryAsync(directory);
    }

    private async Task<DiskItem> ScanDirectoryAsync(DiskDirectory directory)
    {
        IReadOnlyList<ScanEntry> entries = await ReadEntriesAsync(directory).ConfigureAwait(false);
        tally?.AddDirectory();
        foreach (DiskItem? child in await ScanChildrenAsync(directory, entries).ConfigureAwait(false))
        {
            AddIfKept(directory, child);
        }

        return directory;
    }

    // Scans the entries files first, then directories, each in name order: one at a time when sequential, else all at once.
    // A directory is scanned as a task of its own even when sequential: called from here, a deep tree would use up the stack.
    private async Task<DiskItem?[]> ScanChildrenAsync(DiskDirectory directory, IReadOnlyList<ScanEntry> entries)
    {
        List<Task<DiskItem?>> children = [];
        foreach (ScanEntry child in entries.OrderBy(child => child.Kind == ScanEntryKind.Directory).ThenBy(child => child.Name, ByBytes))
        {
            bool isCalled = sequential && child.Kind != ScanEntryKind.Directory;
            Task<DiskItem?> scanned = isCalled ? ScanChildAsync(directory, child) : Task.Run(() => ScanChildAsync(directory, child), cancellationToken);
            children.Add(scanned);
            await WaitWhenSequentialAsync(scanned).ConfigureAwait(false);
        }

        return await Task.WhenAll(children).ConfigureAwait(false);
    }

    // Reads the directory's entries under the gate, or marks it unreadable and gives those read before. As gdu 6.0.0 does (measured,
    // BL-131), a directory read with no entries is flagged empty before any filter, so one a filter empties is not.
    private async Task<IReadOnlyList<ScanEntry>> ReadEntriesAsync(DiskDirectory directory)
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
            _unread.Add((directory.FullPath, GoErrorText.CannotReadDirectory(directory.FullPath, failure.Message)));
            log?.ReadFailed(directory.FullPath, $"open {directory.FullPath}: {failure.Message}");
            return failure.EntriesRead;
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

    // gdu's --min-size hides a directory with no kept file at any depth, unless it, or an entry in it, could not be read;
    // directories are added after their own children, so one holding nothing kept has no children.
    private bool IsHiddenForHoldingNoFile(DiskItem child) =>
        child is DiskDirectory { Children.Count: 0, Flag: not DiskItemFlag.ReadError } && filter.HidesDirectoriesWithoutFiles;

    private async Task<DiskItem?> ScanChildAsync(DiskDirectory directory, ScanEntry child)
    {
        DiskItem? scanned = child.Kind == ScanEntryKind.Directory ? await ScanChildDirectoryAsync(directory, child).ConfigureAwait(false) : ScanFile(directory, child);
        if (findings is not null)
        {
            ReportFound(directory, scanned);
        }

        return scanned;
    }

    // Only what the tree will keep.
    private void ReportFound(DiskDirectory directory, DiskItem? child)
    {
        if (child is not null && !IsHiddenForHoldingNoFile(child))
        {
            findings!.Add(directory, child);
        }
    }

    // As gdu asks: first whether the directory is left out by its path, name or mount, then whether it is on another device. A device
    // that is not known, as on Windows, leaves nothing out.
    private async Task<DiskItem?> ScanChildDirectoryAsync(DiskDirectory directory, ScanEntry child)
    {
        if (skippedMounts.Contains(child.FullPath) || !filter.IncludesDirectory(child))
        {
            log?.DirectoryIgnored(child.FullPath);
            return null;
        }

        if (IsOnAnotherDevice(directory, child))
        {
            log?.DirectoryOnAnotherDeviceIgnored(child.FullPath);
            return null;
        }

        return await ScanDirectoryAsync(new DiskDirectory(child.Name, child)).ConfigureAwait(false);
    }

    private bool IsOnAnotherDevice(DiskDirectory directory, ScanEntry child) =>
        leaveOutOtherDevices && directory.Device != 0 && child.Device is { } device && device != directory.Device;

    private DiskFile? ScanFile(DiskDirectory directory, ScanEntry child)
    {
        if (!filter.MayIncludeByName(child))
        {
            log?.FileIgnoredByName(child.Name);
            return null;
        }

        if (child.StatusRefusal is { } refusal)
        {
            ReportUnread(directory, child, refusal, $"lstat {child.FullPath}: {refusal}");
            return null;
        }

        ScanEntry? file = Follow(child);
        if (file is null)
        {
            ReportBrokenLink(directory, child);
            return null;
        }

        return filter.IncludesFile(file) ? KeepFile(child, file) : null;
    }

    private DiskFile KeepFile(ScanEntry child, ScanEntry followed)
    {
        tally?.AddFile(followed.DiskUsage);
        return new DiskFile(child.Name, followed) { SymlinkTarget = LinkTextOf(child) };
    }

    // gdu keeps a listed link's own text, followed or not; a scanned root keeps none.
    private string LinkTextOf(ScanEntry child) =>
        child.Kind == ScanEntryKind.SymbolicLink ? fileSystem.ReadLinkText(child.FullPath) ?? string.Empty : string.Empty;

    private ScanEntry? Follow(ScanEntry child) =>
        followSymlinks && child.Kind == ScanEntryKind.SymbolicLink ? FollowLink(child) : child;

    // As gdu's followSymlink: a link to a directory stays the link it is, and nothing (null) means the link is broken.
    private ScanEntry? FollowLink(ScanEntry link)
    {
        ScanEntry? target = fileSystem.GetLinkTarget(link.FullPath) ?? AnnexedFile(link) ?? fileSystem.GetEntry(TextFromWorkingDirectory(link));
        if (target is null)
        {
            return null;
        }

        return target.Kind == ScanEntryKind.Directory ? link : target with { Name = link.Name, FullPath = link.FullPath };
    }

    // A git-annex file that is not in this repository: its link, which leads nowhere, still tells its size. Windows has no block count.
    private ScanEntry? AnnexedFile(ScanEntry link)
    {
        string text = showAnnexedSize ? LinkTextOf(link) : string.Empty;
        if (!AnnexedFileKey.IsNamedBy(text))
        {
            return null;
        }

        long size = AnnexedFileKey.SizeIn(text, fileSystem.IsWindows);
        return link with { ApparentSize = size, DiskUsage = fileSystem.IsWindows ? size : link.DiskUsage };
    }

    // gdu looks for a broken link's text from the working directory, not from the link's own, and counts what it finds (measured).
    // A link gone since its directory was read has no text left: its own path is then what is missing.
    private string TextFromWorkingDirectory(ScanEntry link)
    {
        string text = LinkTextOf(link);
        return fileSystem.GetFullPath(text.Length > 0 ? text : link.FullPath);
    }

    private void ReportBrokenLink(DiskDirectory directory, ScanEntry link)
    {
        string reason = BrokenLink.ReasonMissing(TextFromWorkingDirectory(link), fileSystem);
        ReportUnread(directory, link, reason, GoErrorText.StatFailure(LinkTextOf(link), reason, fileSystem.IsWindows));
    }

    // An entry that cannot be read makes its directory one read with errors, and is not in the tree.
    private void ReportUnread(DiskDirectory directory, ScanEntry entry, string reason, string error)
    {
        directory.Flag = DiskItemFlag.ReadError;
        _unread.Add((entry.FullPath, GoErrorText.CannotAccess(entry.FullPath, reason)));
        log?.ReadFailed(entry.FullPath, error);
    }
}
