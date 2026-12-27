using System.Diagnostics.CodeAnalysis;
using Snip.UnixPaths;
using Snip.Walk;

namespace Snip.Ripgrep;

/// <summary>
/// The disk to walk on Linux and macOS, where a name is any bytes. A name that is not UTF-8 is listed, and looked at, by its bytes
/// as <see cref="PathBytes"/> holds them, so it is never taken for the one named with U+FFFD beside it (ADR-0473).
/// </summary>
/// <param name="disk">Answers for every path and name in UTF-8.</param>
// Not measured: coverage is measured on Windows only, where this cannot run. The differential tests on Linux run it.
[ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]
internal sealed class UnixRipgrepWalkFileSystem(IWalkFileSystem disk) : IWalkFileSystem
{
    /// <inheritdoc/>
    public DirectoryItem Describe(string path)
    {
        if (!PathBytes.HasByteOutsideUtf8(path))
        {
            return disk.Describe(path);
        }

        UnixRipgrepPathStatus status = UnixRipgrepPathStatus.OfEntryOrThrow(path);
        return ItemOf(Path.GetFileName(Path.TrimEndingDirectorySeparator(path)), status.IsDirectory, status.IsLink);
    }

    /// <inheritdoc/>
    public FollowedFile Follow(string path)
    {
        if (!PathBytes.HasByteOutsideUtf8(path))
        {
            return disk.Follow(path);
        }

        UnixRipgrepPathStatus status = UnixRipgrepPathStatus.OfTargetOrThrow(path);
        return new FollowedFile(new FileIdentity(status.Device, status.Inode), status.IsDirectory ? FileAttributes.Directory : FileAttributes.Normal);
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

    // Some file systems tell no types.
    private static IEnumerable<DirectoryItem> ListByBytes(string directory) =>
        UnixFiles.NamesIn(directory).Select(entry => entry.Type != 0
            ? ItemOf(entry.Name, entry.IsDirectory, entry.IsLink)
            : ItemOfUntyped(directory, entry.Name));

    private static DirectoryItem ItemOfUntyped(string directory, string name)
    {
        UnixRipgrepPathStatus? status = UnixRipgrepPathStatus.OfEntry(Path.Join(directory, name));
        return ItemOf(name, status?.IsDirectory == true, status?.IsLink == true);
    }

    private static DirectoryItem ItemOf(string name, bool isDirectory, bool isLink)
    {
        FileAttributes attributes = isDirectory ? FileAttributes.Directory : isLink ? FileAttributes.ReparsePoint : FileAttributes.None;
        return new DirectoryItem(name, name.StartsWith('.') ? attributes | FileAttributes.Hidden : attributes, isLink);
    }
}
