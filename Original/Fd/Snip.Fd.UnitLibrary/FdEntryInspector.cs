using System.Diagnostics.CodeAnalysis;
using Snip.Fd.Filters;
using Snip.Walk;

namespace Snip.Fd;

/// <summary>Describes a walked entry to fd's filters, reading the disk only for what the <c>-t</c>, time and owner options need.</summary>
/// <param name="typeReader">Reads what <c>-t</c> needs to know.</param>
/// <param name="readOwner">
/// Reads the user and group ids that own an entry, or null when they cannot be read; null to read none
/// (Windows, where fd has no <c>-o</c>).
/// </param>
internal sealed class FdEntryInspector(IFdEntryTypeReader typeReader, Func<string, (uint UserId, uint GroupId)?>? readOwner = null)
{
    // What File.GetLastWriteTimeUtc gives for a path that leads to nothing.
    private static readonly DateTime TimeOfNoFile = DateTime.FromFileTimeUtc(0);

    /// <summary>The inspector for the platform Snip runs on.</summary>
    /// <remarks>Its owner reader is never called on Windows, where fd's command line has no <c>-o</c>.</remarks>
    public static FdEntryInspector ForCurrentPlatform { get; } = new(SelectTypeReader(), UnixFileOwnerReader.Read);

    /// <summary>Gives an inspector that remembers nothing an earlier search read.</summary>
    /// <returns>The inspector for one search.</returns>
    public FdEntryInspector ForOneSearch() => new(typeReader.ForOneSearch(), readOwner);

    /// <summary>Describes <paramref name="entry"/>.</summary>
    /// <param name="entry">The walked entry; a link the walk followed is given as its target and as no link, under its own name.</param>
    /// <param name="listedPath">The full path of the entry itself, also when it is a followed link.</param>
    /// <param name="types">The types an entry may have; what they do not ask is not read. Null when any will do.</param>
    /// <param name="readsLastWriteTime">Whether to read when it was last modified; otherwise null.</param>
    /// <param name="readsOwner">Whether to read who owns it; otherwise its user and group ids are null.</param>
    public FilterEntry Describe(WalkEntry entry, string listedPath, TypeFilter? types, bool readsLastWriteTime = false, bool readsOwner = false)
    {
        EntryKind kind = KindOf(entry, listedPath, types);
        DateTimeOffset? lastWriteTime = readsLastWriteTime ? ReadLastWriteTime(ListedPath.OfEntry(entry.FullPath)) : null;
        FilterEntry described = new(entry.Name, kind, 0, lastWriteTime, IsExecutable: false, IsEmpty: false);
        if (types is not null && types.Names(kind))
        {
            described = WithWhatTypesAsk(described, entry, listedPath, types);
        }

        return readsOwner ? WithOwner(described, entry.FullPath) : described;
    }

    private FilterEntry WithWhatTypesAsk(FilterEntry described, WalkEntry entry, string listedPath, TypeFilter types) => described with
    {
        IsExecutable = types.ExecutablesOnly && typeReader.IsExecutable(listedPath, entry.IsDirectory || entry.IsLink),
        IsEmpty = types.EmptyOnly && IsEmpty(entry.FullPath, described.Kind),
    };

    private FilterEntry WithOwner(FilterEntry described, string path)
    {
        (uint UserId, uint GroupId)? owner = readOwner?.Invoke(path);
        return described with { UserId = owner?.UserId, GroupId = owner?.GroupId };
    }

    /// <summary>
    /// Reads when a file or directory was last modified, in UTC.
    /// </summary>
    /// <param name="path">The entry's full path.</param>
    /// <returns>The time, or null for an entry that is gone since the walk read it or whose status may not be read.</returns>
    internal static DateTimeOffset? ReadLastWriteTime(string path)
    {
        try
        {
            DateTime written = File.GetLastWriteTimeUtc(path);
            return written == TimeOfNoFile ? null : new DateTimeOffset(written, TimeSpan.Zero);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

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

    // The walk knows a directory and a link. The rest is a file unless a -t given tells files from pipes, sockets and devices, or the
    // entry is marked as a link the walk could not read, in a folder that may only be listed.
    private EntryKind KindOf(WalkEntry entry, string listedPath, TypeFilter? types) =>
        entry.IsDirectory ? EntryKind.Directory
        : entry.IsLink ? EntryKind.Symlink
        : types is not null && (types.NamesMoreThanDirectoriesAndLinks || entry.Attributes.HasFlag(FileAttributes.ReparsePoint)) ? typeReader.ReadKind(listedPath)
        : EntryKind.File;

    // Not measured: coverage is measured on Windows only, where the other platforms' arm cannot run.
    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    private static IFdEntryTypeReader SelectTypeReader() =>
        OperatingSystem.IsWindows() ? new WindowsFdEntryTypeReader() : new UnixFdEntryTypeReader();
}
