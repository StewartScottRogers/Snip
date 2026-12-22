using Snip.Walk;

namespace Snip.Fzf.Source.Walking;

/// <summary>Questions to a file system that may have no answer.</summary>
internal static class WalkFileSystemExtensions
{
    /// <summary>What the full path leads to once every link is followed, or <see langword="null"/> when that cannot be found out.</summary>
    public static FollowedFile? TryFollow(this IWalkFileSystem fileSystem, string path)
    {
        try
        {
            return fileSystem.Follow(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
