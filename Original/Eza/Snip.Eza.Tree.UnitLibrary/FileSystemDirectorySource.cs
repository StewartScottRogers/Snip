using System.IO.Enumeration;
using Snip.Eza.Metadata;
using Snip.Eza.Sorting;

namespace Snip.Eza.Tree;

/// <summary>
/// Reads directories from the file system for the walks. Entries come in the order <see cref="InListingOrder"/> gives, which is the
/// order entries that sort alike are listed in.
/// </summary>
/// <param name="metadataOf">
/// Reads an entry's own metadata (a symbolic link's, not its target's) from its full path; it is also given the kind the
/// directory itself records, which is all there is to show for an entry that cannot be read.
/// </param>
public sealed class FileSystemDirectorySource(Func<string, EntryKind, EntryMetadata> metadataOf) : IEzaDirectorySource
{
    // As many as Linux follows in one path.
    private const int MaximumLinkCount = 40;

    private static readonly EnumerationOptions EveryEntry = new() { AttributesToSkip = FileAttributes.None, IgnoreInaccessible = false };

    /// <inheritdoc/>
    public IReadOnlyList<EzaEntry> ReadEntries(string directoryPath) =>
    [
        .. InListingOrder(new FileSystemEnumerable<(string Name, string Path, EntryKind Kind)>(directoryPath, NameAndKind, EveryEntry), OperatingSystem.IsWindows())
            .Select(entry => new EzaEntry(entry.Name, metadataOf(entry.Path, entry.Kind)) { LinksToDirectory = LinksToDirectory(entry.Path) }),
    ];

    /// <inheritdoc/>
    public string IdentityOf(string directoryPath)
    {
        int linkCount = 0;
        return IdentityOf(directoryPath, ref linkCount);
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

    // Not EnumerateFileSystemInfos, which on Linux throws for every entry of a directory that may be read but not searched.
    private static (string Name, string Path, EntryKind Kind) NameAndKind(ref FileSystemEntry entry) =>
        (entry.FileName.ToString(), entry.ToFullPath(), KindOf(entry.Attributes));

    private static bool LinksToDirectory(string path) => new FileInfo(path).LinkTarget is not null && Directory.Exists(path);

    // Links that lead to each other have no end, so the one that is one too many is taken as it stands.
    private static string IdentityOf(string directoryPath, ref int linkCount)
    {
        DirectoryInfo directory = new(Path.GetFullPath(directoryPath));
        string path = directory.Parent is { } parent
            ? Path.Join(IdentityOf(parent.FullName, ref linkCount), directory.Name)
            : directory.FullName;
        string? target = new DirectoryInfo(path).LinkTarget;
        if (target is null || linkCount >= MaximumLinkCount)
        {
            return path;
        }

        linkCount++;
        return IdentityOf(Path.GetFullPath(target, Path.GetDirectoryName(path)!), ref linkCount);
    }
}
