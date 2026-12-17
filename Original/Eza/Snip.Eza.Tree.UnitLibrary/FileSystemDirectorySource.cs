using Snip.Eza.Metadata;
using Snip.Eza.Sorting;

namespace Snip.Eza.Tree;

/// <summary>
/// Reads directories from the file system for the walks. Entries come in ordinal name order, so a walk's order
/// never depends on the order the platform enumerates a directory in.
/// </summary>
/// <param name="metadataOf">Reads an entry's own metadata (a symbolic link's, not its target's).</param>
public sealed class FileSystemDirectorySource(Func<FileSystemInfo, EntryMetadata> metadataOf) : IEzaDirectorySource
{
    /// <inheritdoc/>
    public IReadOnlyList<EzaEntry> ReadEntries(string directoryPath) =>
    [
        .. new DirectoryInfo(directoryPath)
            .EnumerateFileSystemInfos()
            .OrderBy(info => info.Name, StringComparer.Ordinal)
            .Select(info => new EzaEntry(info.Name, metadataOf(info)) { LinksToDirectory = LinksToDirectory(info) }),
    ];

    /// <inheritdoc/>
    public string IdentityOf(string directoryPath)
    {
        DirectoryInfo directory = new(Path.GetFullPath(directoryPath));
        string path = directory.Parent is { } parent
            ? Path.Join(IdentityOf(parent.FullName), directory.Name)
            : directory.FullName;
        string? target = new DirectoryInfo(path).LinkTarget;
        return target is null ? path : IdentityOf(Path.GetFullPath(target, Path.GetDirectoryName(path)!));
    }

    private static bool LinksToDirectory(FileSystemInfo info) => info.LinkTarget is not null && Directory.Exists(info.FullName);
}
