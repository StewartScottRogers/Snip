using System.Diagnostics.CodeAnalysis;
using System.IO.Enumeration;
using Snip.Eza.Metadata;
using Snip.Eza.Metadata.Reading;
using Snip.Eza.Sorting;
using Snip.UnixPaths;

namespace Snip.Eza.Tree;

/// <summary>
/// Reads directories from the file system for the walks. Entries come in the order <see cref="InListingOrder"/> gives, which is the
/// order entries that sort alike are listed in. On Linux and macOS names are read by their bytes (ADR-0423).
/// </summary>
/// <param name="metadataOf">
/// Reads an entry's own metadata (a symbolic link's, not its target's) from its full path; it is also given the kind the
/// directory itself records, which is all there is to show for an entry that cannot be read.
/// </param>
public sealed class FileSystemDirectorySource(Func<string, EntryKind, EntryMetadata> metadataOf) : IEzaDirectorySource
{
    // As many as Linux follows in one path.
    private const int MaximumLinkCount = 40;

    private const string NetworkPrefix = @"\\";
    private const string ExtendedPrefix = @"\\?\";
    private const string ExtendedNetworkPrefix = @"\\?\UNC\";

    private static readonly EnumerationOptions EveryEntry = new() { AttributesToSkip = FileAttributes.None, IgnoreInaccessible = false };

    /// <inheritdoc/>
    public IReadOnlyList<EzaEntry> ReadEntries(string directoryPath) =>
    [
        .. InListingOrder(EntriesIn(directoryPath), OperatingSystem.IsWindows())
            .Select(entry => new EzaEntry(ShownName(entry.Name), metadataOf(entry.Path, entry.Kind)) { NameInDirectory = entry.Name, LinksToDirectory = LinksToDirectory(entry.Path) }),
    ];

    /// <inheritdoc/>
    public string IdentityOf(string directoryPath)
    {
        int linkCount = 0;
        return IdentityOf(directoryPath, ref linkCount);
    }

    /// <summary>
    /// Returns the path to read a directory's entries from. Windows drops spaces and dots at the end of a path but not before a
    /// separator, and eza 0.23.5 asks for the entries below the path as typed (measured): <c>src </c> is the directory <c>src</c> for its
    /// facts, and its entries are those of a directory really named <c>src </c>, most often none. .NET would give those of <c>src</c>.
    /// </summary>
    /// <param name="directoryPath">The directory's path, as typed or as the walk reached it.</param>
    /// <param name="windows">Whether the path is a Windows path.</param>
    /// <returns>The path as given, or the full path with its spaces and dots kept.</returns>
    internal static string EnumeratedPath(string directoryPath, bool windows)
    {
        if (!windows || directoryPath[^1] is not (' ' or '.'))
        {
            return directoryPath;
        }

        string searched = Path.GetDirectoryName(Path.GetFullPath(Path.Join(directoryPath, "x")))!;
        return searched == Path.GetFullPath(directoryPath) ? directoryPath : WithExtendedPrefix(searched);
    }

    /// <summary>
    /// Returns a directory's entries in the order the sorts are given them: off Windows the order the directory itself gives, as
    /// eza 0.23.5 does (measured, ADR-0344), and on Windows ordinal name order.
    /// </summary>
    /// <param name="entries">The entries, in the order the directory gives them.</param>
    /// <param name="windows">Whether the directory is read on Windows.</param>
    /// <returns>The entries in order.</returns>
    internal static IEnumerable<(string Name, string Path, EntryKind Kind)> InListingOrder(IEnumerable<(string Name, string Path, EntryKind Kind)> entries, bool windows) =>
        windows ? entries.OrderBy(entry => entry.Name, StringComparer.Ordinal) : entries;

    /// <summary>Returns the kind an entry's attributes tell: a symbolic link, a directory or a file.</summary>
    /// <param name="attributes">The attributes, as the directory records them.</param>
    /// <returns>The kind.</returns>
    internal static EntryKind KindOf(FileAttributes attributes)
    {
        if (attributes.HasFlag(FileAttributes.ReparsePoint))
        {
            return EntryKind.Symlink;
        }

        return attributes.HasFlag(FileAttributes.Directory) ? EntryKind.Directory : EntryKind.File;
    }

    private static string WithExtendedPrefix(string fullPath) =>
        fullPath.StartsWith(NetworkPrefix, StringComparison.Ordinal) ? ExtendedNetworkPrefix + fullPath[NetworkPrefix.Length..] : ExtendedPrefix + fullPath;

    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    private static IEnumerable<(string Name, string Path, EntryKind Kind)> EntriesIn(string directoryPath) =>
        OperatingSystem.IsWindows()
            ? new FileSystemEnumerable<(string Name, string Path, EntryKind Kind)>(EnumeratedPath(directoryPath, windows: true), NameAndKind, EveryEntry)
            : UnixFiles.NamesIn(directoryPath).Select(entry => (entry.Name, Path.Join(directoryPath, entry.Name), KindOf(entry)));

    [ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]
    private static EntryKind KindOf(UnixEntryName entry)
    {
        if (entry.IsLink)
        {
            return EntryKind.Symlink;
        }

        return entry.IsDirectory ? EntryKind.Directory : EntryKind.File;
    }

    // A Windows name may hold half a surrogate pair, which stands for no byte.
    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    private static string ShownName(string name) => OperatingSystem.IsWindows() ? name : PathBytes.ReplacementTextOf(name);

    // Not EnumerateFileSystemInfos, which on Linux throws for every entry of a directory that may be read but not searched.
    private static (string Name, string Path, EntryKind Kind) NameAndKind(ref FileSystemEntry entry) =>
        (entry.FileName.ToString(), entry.ToFullPath(), KindOf(entry.Attributes));

    private static bool LinksToDirectory(string path) => SystemLinkTargetMetadataReader.TextOf(path) is not null && SystemLinkTargetMetadataReader.LeadsToDirectory(path);

    // Links that lead to each other have no end, so the one that is one too many is taken as it stands.
    private static string IdentityOf(string directoryPath, ref int linkCount)
    {
        DirectoryInfo directory = new(PathFiles.FullPath(directoryPath));
        string path = directory.Parent is { } parent
            ? Path.Join(IdentityOf(parent.FullName, ref linkCount), directory.Name)
            : directory.FullName;
        string? target = SystemLinkTargetMetadataReader.FollowedTextOf(path);
        if (target is null || linkCount >= MaximumLinkCount)
        {
            return path;
        }

        linkCount++;
        return IdentityOf(Path.GetFullPath(target, Path.GetDirectoryName(path)!), ref linkCount);
    }
}
