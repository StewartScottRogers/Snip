using Snip.Walk;

namespace Snip.Fd;

/// <summary>
/// The real disk, but for directories named <c>locked</c>, which cannot be listed, and ones named <c>mounted</c>,
/// which are on another file system: neither can be made in a temporary directory on every platform.
/// </summary>
internal sealed class PartlyRefusingFileSystem : IWalkFileSystem
{
    private readonly DiskWalkFileSystem disk = new();

    public DirectoryItem Describe(string path) => disk.Describe(path);

    public FollowedFile Follow(string path)
    {
        FollowedFile found = disk.Follow(path);
        return NameOf(path) == "mounted"
            ? found with { Identity = found.Identity with { FileSystem = found.Identity.FileSystem + 1 } }
            : found;
    }

    public IEnumerable<DirectoryItem> List(string path) =>
        NameOf(path) == "locked" ? throw new UnauthorizedAccessException() : disk.List(path);

    private static string NameOf(string path) => Path.GetFileName(Path.TrimEndingDirectorySeparator(path));
}
