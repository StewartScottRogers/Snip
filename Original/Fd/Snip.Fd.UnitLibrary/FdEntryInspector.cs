using Snip.Fd.Filters;
using Snip.Walk;

namespace Snip.Fd;

/// <summary>Describes a walked entry to fd's filters, reading the disk only for what <c>-t x</c>, <c>-t e</c> and the time options need.</summary>
/// <param name="readsExecuteBits">
/// Whether files carry Unix execute bits. Where they do not (Windows), fd counts no file executable.
/// </param>
/// <param name="readMode">Reads a file's Unix permission bits.</param>
/// <param name="readOwner">
/// Reads the user and group ids that own an entry, or null when they cannot be read; null to read none
/// (Windows, where fd has no <c>-o</c>).
/// </param>
internal sealed class FdEntryInspector(bool readsExecuteBits, Func<string, UnixFileMode> readMode, Func<string, (uint UserId, uint GroupId)?>? readOwner = null)
{
    private const UnixFileMode ExecuteBits = UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;

    /// <summary>The inspector for the platform Snip runs on.</summary>
    /// <remarks>Its owner reader is never called on Windows, where fd's command line has no <c>-o</c>.</remarks>
    public static FdEntryInspector ForCurrentPlatform { get; } = new(!OperatingSystem.IsWindows(), ReadUnixMode, UnixFileOwnerReader.Read);

    /// <summary>Describes <paramref name="entry"/>.</summary>
    /// <param name="entry">The walked entry.</param>
    /// <param name="readsDetails">Whether to read whether it is executable or empty; otherwise both are false.</param>
    /// <param name="readsLastWriteTime">Whether to read when it was last modified; otherwise <see langword="default"/>.</param>
    /// <param name="readsOwner">Whether to read who owns it; otherwise its user and group ids are null.</param>
    public FilterEntry Describe(WalkEntry entry, bool readsDetails, bool readsLastWriteTime = false, bool readsOwner = false)
    {
        EntryKind kind = KindOf(entry);
        FilterEntry described = new(
            entry.Name,
            kind,
            0,
            readsLastWriteTime ? ReadLastWriteTime(ListedPath.OfEntry(entry.FullPath)) : default,
            readsDetails && IsExecutable(entry.FullPath, kind),
            readsDetails && IsEmpty(entry.FullPath, kind));
        return readsOwner ? WithOwner(described, entry.FullPath) : described;
    }

    private FilterEntry WithOwner(FilterEntry described, string path)
    {
        (uint UserId, uint GroupId)? owner = readOwner?.Invoke(path);
        return described with { UserId = owner?.UserId, GroupId = owner?.GroupId };
    }

    /// <summary>
    /// Reads when a file or directory was last modified, in UTC; an entry gone since the walk read it
    /// gives 1601-01-01 00:00 UTC, as <see cref="File.GetLastWriteTimeUtc(string)"/> does.
    /// </summary>
    /// <param name="path">The entry's full path.</param>
    internal static DateTimeOffset ReadLastWriteTime(string path) =>
        new(File.GetLastWriteTimeUtc(path), TimeSpan.Zero);

    /// <summary>Reads a file's Unix permission bits through <see cref="FileSystemInfo.UnixFileMode"/>.</summary>
    /// <param name="path">The file's full path.</param>
    internal static UnixFileMode ReadUnixMode(string path) => new FileInfo(path).UnixFileMode;

    /// <summary>Whether <paramref name="path"/> is an empty file or a directory with no entries; false when it cannot be read.</summary>
    /// <param name="path">The entry's full path.</param>
    /// <param name="kind">What kind of entry it is.</param>
    internal static bool IsEmpty(string path, EntryKind kind)
    {
        try
        {
            return kind switch
            {
                EntryKind.File => new FileInfo(ListedPath.OfEntry(path)).Length == 0,
                EntryKind.Directory => !Directory.EnumerateFileSystemEntries(ListedPath.OfFolder(path)).Any(),
                _ => false,
            };
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static EntryKind KindOf(WalkEntry entry) =>
        entry.IsDirectory ? EntryKind.Directory : entry.IsLink ? EntryKind.Symlink : EntryKind.File;

    private bool IsExecutable(string path, EntryKind kind) =>
        kind == EntryKind.File && readsExecuteBits && (readMode(path) & ExecuteBits) != 0;
}
