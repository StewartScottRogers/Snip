using Snip.UnixPaths;

namespace Snip.Gdu.Scanner.Unix;

/// <summary>Turns what Linux and macOS tell of files into scan entries, with every name's bytes kept (<see cref="PathBytes"/>, ADR-0297).</summary>
/// <param name="directories">Reads directories and symbolic links.</param>
/// <param name="statuses">Reads what is at a path.</param>
internal sealed class UnixScanFiles(IUnixDirectoryReader directories, IUnixFileStatusReader statuses)
{
    /// <summary>Reads one entry without following a symbolic link.</summary>
    /// <param name="fullPath">The entry's absolute path.</param>
    /// <returns>The entry, or <see langword="null"/> when nothing is there.</returns>
    public ScanEntry? GetEntry(string fullPath) =>
        statuses.ReadWithoutFollowing(fullPath) is { } status ? EntryOf(NameOf(fullPath), fullPath, status) : null;

    /// <summary>Reads the text a symbolic link holds.</summary>
    /// <param name="fullPath">The link's absolute path.</param>
    /// <returns>The text, or <see langword="null"/> when nothing there is a link.</returns>
    public string? ReadLinkText(string fullPath) => directories.ReadLinkText(fullPath);

    /// <summary>Lists a directory's entries.</summary>
    /// <param name="fullPath">The directory's absolute path.</param>
    /// <returns>Its entries, in the order the system gives them.</returns>
    /// <exception cref="DirectoryReadException">The directory cannot be read to its end; it holds the entries that were read.</exception>
    public IReadOnlyList<ScanEntry> ReadDirectory(string fullPath)
    {
        UnixDirectoryListing listing = directories.Read(fullPath);
        string prefix = fullPath.EndsWith('/') ? fullPath : fullPath + "/";
        ScanEntry[] entries = [.. listing.Entries.Select(entry => EntryOf(entry, prefix + entry.Name))];
        return listing.Failure is null ? entries : throw new DirectoryReadException(listing.Failure) { EntriesRead = entries };
    }

    // The root directory is its own name.
    private static string NameOf(string fullPath) => fullPath.Length == 1 ? fullPath : fullPath[(fullPath.LastIndexOf('/') + 1)..];

    // As in gdu, what the system refuses to describe is of the type its directory tells, with no size and no time.
    private static ScanEntry EntryOf(UnixDirectoryEntry entry, string fullPath) =>
        entry.Status is { } status
            ? EntryOf(entry.Name, fullPath, status)
            : new ScanEntry(entry.Name, fullPath, UnixFileStatus.KindOf(entry.TypeBits), 0, 0, DateTimeOffset.MinValue) { StatusRefusal = entry.Refusal };

    private static ScanEntry EntryOf(string name, string fullPath, UnixFileStatus status)
    {
        ScanEntryKind kind = UnixFileStatus.KindOf(status.Mode);
        return new ScanEntry(name, fullPath, kind, kind == ScanEntryKind.Directory ? 0 : status.Size, status.DiskUsage, status.ModificationTime)
        {
            Device = status.Device,
            Inode = status.Inode,
            LinkCount = status.LinkCount,
            IsPipeSocketOrDevice = status.IsPipeSocketOrDevice,
        };
    }
}
