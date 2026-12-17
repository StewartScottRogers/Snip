using System.Text;

namespace Snip.Bat.Decorations.Changes;

/// <summary>
/// Finds the Git repository a directory belongs to, as libgit2's <c>Repository::discover</c> does for bat:
/// the nearest directory upwards holding a <c>.git</c> directory, or a <c>.git</c> file naming a linked worktree's Git directory.
/// </summary>
public static class GitRepositoryLocator
{
    private const string GitDirectoryPrefix = "gitdir:";

    /// <summary>
    /// Walks up from a directory to the nearest repository.
    /// </summary>
    /// <param name="directory">The full path to start from.</param>
    /// <param name="files">The file-system seam.</param>
    /// <returns>The repository's location, or <see langword="null"/> when no directory above holds one.</returns>
    public static GitRepositoryLocation? Find(string directory, IGitRepositoryFiles files)
    {
        ArgumentNullException.ThrowIfNull(files);
        for (string? candidate = directory; candidate is not null; candidate = Path.GetDirectoryName(candidate))
        {
            GitRepositoryLocation? location = LocationAt(candidate, files);
            if (location is not null)
            {
                return location;
            }
        }

        return null;
    }

    private static GitRepositoryLocation? LocationAt(string directory, IGitRepositoryFiles files)
    {
        string dotGit = Path.Combine(directory, ".git");
        string? gitDirectory = files.DirectoryExists(dotGit) ? dotGit : LinkedGitDirectory(directory, dotGit, files);
        return gitDirectory is not null && files.FileExists(Path.Combine(gitDirectory, "HEAD"))
            ? new GitRepositoryLocation(directory, gitDirectory, CommonDirectory(gitDirectory, files))
            : null;
    }

    private static string? LinkedGitDirectory(string directory, string dotGit, IGitRepositoryFiles files)
    {
        if (!files.FileExists(dotGit))
        {
            return null;
        }

        string text = ReadText(dotGit, files);
        return text.StartsWith(GitDirectoryPrefix, StringComparison.Ordinal)
            ? Path.GetFullPath(Path.Combine(directory, text[GitDirectoryPrefix.Length..].Trim()))
            : null;
    }

    private static string CommonDirectory(string gitDirectory, IGitRepositoryFiles files)
    {
        string commonFile = Path.Combine(gitDirectory, "commondir");
        return files.FileExists(commonFile)
            ? Path.GetFullPath(Path.Combine(gitDirectory, ReadText(commonFile, files)))
            : gitDirectory;
    }

    private static string ReadText(string path, IGitRepositoryFiles files) => Encoding.UTF8.GetString(files.ReadAllBytes(path)).Trim();
}
