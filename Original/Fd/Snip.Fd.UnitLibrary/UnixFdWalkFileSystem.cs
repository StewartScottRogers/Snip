using System.Diagnostics.CodeAnalysis;
using Snip.Fd.Output;
using Snip.UnixPaths;
using Snip.Walk;

namespace Snip.Fd;

/// <summary>
/// The disk to walk on Linux and macOS, where a name is any bytes. A name that is not UTF-8 is listed, and looked at, by its bytes
/// as <see cref="PathBytes"/> holds them, so it is never taken for the one named with U+FFFD beside it (ADR-0454).
/// </summary>
/// <param name="disk">Answers for every path and name in UTF-8.</param>
// Not measured: coverage is measured on Windows only, where this cannot run. FdNameBytesTests run it elsewhere.
[ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]
internal sealed class UnixFdWalkFileSystem(IWalkFileSystem disk) : IWalkFileSystem
{
    /// <inheritdoc/>
    public DirectoryItem Describe(string path) => PathBytes.HasByteOutsideUtf8(path)
        ? ItemOf(Path.GetFileName(Path.TrimEndingDirectorySeparator(path)), UnixFdPathStatus.OfEntryOrThrow(path).Kind)
        : disk.Describe(path);

    /// <inheritdoc/>
    public FollowedFile Follow(string path)
    {
        if (!PathBytes.HasByteOutsideUtf8(path))
        {
            return disk.Follow(path);
        }

        UnixFdPathStatus status = UnixFdPathStatus.OfTargetOrThrow(path);
        return new FollowedFile(
            new FileIdentity(status.Device, status.Inode),
            status.Kind == FdFileKind.Directory ? FileAttributes.Directory : FileAttributes.Normal);
    }

    /// <inheritdoc/>
    public IEnumerable<DirectoryItem> List(string path)
    {
        if (PathBytes.HasByteOutsideUtf8(path))
        {
            return ListByBytes(path);
        }

        // .NET reads what is not UTF-8 as U+FFFD, so only a folder that shows one is read again.
        List<DirectoryItem> items = [.. disk.List(path)];
        return items.Exists(item => MayStandForBytes(item.Name))
            ? items.Where(item => !MayStandForBytes(item.Name)).Concat(ListByBytes(path).Where(item => MayStandForBytes(PathBytes.ReplacementTextOf(item.Name))))
            : items;
    }

    private static bool MayStandForBytes(string name) => name.Contains('\uFFFD', StringComparison.Ordinal);

    private static IEnumerable<DirectoryItem> ListByBytes(string directory) =>
        UnixFiles.NamesIn(directory).Select(entry => ItemOf(entry.Name, KindOf(directory, entry)));

    // Some file systems tell no types.
    private static FdFileKind KindOf(string directory, UnixEntryName entry) =>
        entry.IsLink ? FdFileKind.Link
        : entry.IsDirectory ? FdFileKind.Directory
        : entry.Type != 0 ? FdFileKind.File
        : UnixFdPathStatus.OfEntry(Path.Join(directory, entry.Name))?.Kind ?? FdFileKind.File;

    private static DirectoryItem ItemOf(string name, FdFileKind kind)
    {
        FileAttributes attributes = kind switch
        {
            FdFileKind.Directory => FileAttributes.Directory,
            FdFileKind.Link => FileAttributes.ReparsePoint,
            _ => FileAttributes.None,
        };
        return new DirectoryItem(name, name.StartsWith('.') ? attributes | FileAttributes.Hidden : attributes, kind == FdFileKind.Link);
    }
}
