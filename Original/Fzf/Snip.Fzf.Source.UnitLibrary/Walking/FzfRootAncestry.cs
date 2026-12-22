using Snip.Walk;

namespace Snip.Fzf.Source.Walking;

/// <summary>
/// The directories around one walker root that a link must not lead the walk back into: fzf leaves out a link to the root
/// or a directory above it, and lists but does not enter a link to a directory the root's own path goes through.
/// </summary>
internal sealed class FzfRootAncestry
{
    private readonly HashSet<FileIdentity> rootAndAbove;
    private readonly HashSet<FileIdentity> onRootPath;

    /// <summary>Identifies the directories.</summary>
    /// <param name="system">The file system the root is on.</param>
    /// <param name="root">The root, as the walk starts from it.</param>
    public FzfRootAncestry(FzfWalkerSystem system, string root)
    {
        string[] rootPath = [.. SelfAndAbove(root).Select(path => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path, system.WorkingDirectory)))];

        // Go resolves no path that goes through a junction, and fzf then leaves no link out (measured on Windows).
        rootAndAbove = rootPath.Any(system.IsJunction) ? [] : IdentitiesOf(system, SelfAndAbove(RealPath(rootPath[0], system.ReadLinkTarget)));
        onRootPath = IdentitiesOf(system, Path.IsPathRooted(root) ? rootPath : rootPath.Append(system.WorkingDirectory));
    }

    /// <summary>Gets a value indicating whether a link to the root is left out; it is not when the root's path goes through a junction.</summary>
    public bool LeavesOutLinksToRoot => rootAndAbove.Count > 0;

    /// <summary>Whether links to the directory are left out: it is the root or above it, with every link in the root's path resolved.</summary>
    public bool IsLeftOut(FileIdentity directory) => rootAndAbove.Contains(directory);

    /// <summary>Whether the root's path, as it was given, goes through or ends at the directory.</summary>
    public bool IsOnRootPath(FileIdentity directory) => onRootPath.Contains(directory);

    private static HashSet<FileIdentity> IdentitiesOf(FzfWalkerSystem system, IEnumerable<string> directories) =>
        [.. directories.Select(system.FileSystem.TryFollow).OfType<FollowedFile>().Select(directory => directory.Identity)];

    private static IEnumerable<string> SelfAndAbove(string path)
    {
        for (string? directory = path; !string.IsNullOrEmpty(directory); directory = Path.GetDirectoryName(directory))
        {
            yield return directory;
        }
    }

    private static string RealPath(string fullPath, Func<string, FileSystemInfo?> readLinkTarget)
    {
        try
        {
            return ResolveLinks(fullPath, readLinkTarget);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return fullPath;
        }
    }

    private static string ResolveLinks(string fullPath, Func<string, FileSystemInfo?> readLinkTarget)
    {
        if (Path.GetDirectoryName(fullPath) is not string parent)
        {
            return fullPath;
        }

        string path = Path.Join(ResolveLinks(parent, readLinkTarget), Path.GetFileName(fullPath));
        return readLinkTarget(path) is FileSystemInfo target ? ResolveLinks(target.FullName, readLinkTarget) : path;
    }
}
