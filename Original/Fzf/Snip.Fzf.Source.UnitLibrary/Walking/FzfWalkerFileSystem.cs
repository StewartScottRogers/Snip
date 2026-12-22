using Snip.Walk;

namespace Snip.Fzf.Source.Walking;

/// <summary>
/// Lists directories as fzf's walker does: regular files first, then links and the like, then directories, each in the
/// order of their names (fastwalk's <c>SortFilesFirst</c>), and a Windows junction as a file.
/// </summary>
/// <param name="disk">The file system listed.</param>
/// <param name="isJunction">Whether the link at a full path is a junction.</param>
internal sealed class FzfWalkerFileSystem(IWalkFileSystem disk, Func<string, bool> isJunction) : IWalkFileSystem
{
    /// <inheritdoc/>
    public DirectoryItem Describe(string path) => disk.Describe(path);

    /// <inheritdoc/>
    public FollowedFile Follow(string path) => disk.Follow(path);

    /// <inheritdoc/>
    public IEnumerable<DirectoryItem> List(string path) =>
        disk.List(path)
            .OrderBy(ListingRank)
            .ThenBy(item => item.Name, StringComparer.Ordinal)
            .Select(item => item.IsLink && isJunction(Path.Join(path, item.Name)) ? AsFile(item) : item);

    private static int ListingRank(DirectoryItem item)
    {
        if (item.IsLink)
        {
            return 1;
        }

        return item.Attributes.HasFlag(FileAttributes.Directory) ? 2 : 0;
    }

    private static DirectoryItem AsFile(DirectoryItem junction) =>
        junction with { Attributes = junction.Attributes & ~FileAttributes.Directory, IsLink = false };
}
