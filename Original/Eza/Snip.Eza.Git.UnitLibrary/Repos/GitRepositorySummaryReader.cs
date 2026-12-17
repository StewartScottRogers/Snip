using Snip.Eza.Git.Objects;
using Snip.Eza.Git.Status;

namespace Snip.Eza.Git.Repos;

/// <summary>
/// Reads the --git-repos column eza 0.23.5 shows for a directory. A directory is a repository's top when it holds a
/// .git directory or a "gitdir:" file naming a git directory, or when it is itself the git directory of the repository
/// it sits in (a ".git" folder, whose working tree is its parent). The git directory must hold a HEAD file, and its
/// common directory an objects and a refs folder, as git requires. Anything else, a bare repository and a folder inside
/// a working tree included, is shown "- -".
/// </summary>
public static class GitRepositorySummaryReader
{
    /// <summary>Reads the summary eza shows for a directory it lists.</summary>
    /// <param name="directory">The directory's path, full or relative to the current directory.</param>
    /// <param name="globalExcludesFile">The full path of git's global excludes file, or <see langword="null"/> for none.</param>
    /// <returns>The directory's summary; <see cref="GitRepositorySummary.NotRepository"/> when it is not a repository's top.</returns>
    public static GitRepositorySummary Read(string directory, string? globalExcludesFile)
    {
        ArgumentNullException.ThrowIfNull(directory);
        string fullPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
        GitRepositoryLocation? location = GitRepositoryLocator.Find(fullPath);
        if (location is null || !IsTopOf(location, fullPath) || !IsGitDirectory(location))
        {
            return GitRepositorySummary.NotRepository;
        }

        GitRepositoryStatus status = GitRepositoryStatus.Open(location.WorkTreeDirectory, globalExcludesFile)!;
        GitRepositoryState state = status.StatusOf(location.WorkTreeDirectory, isDirectory: true) == GitStatus.Unmodified
            ? GitRepositoryState.Clean
            : GitRepositoryState.Changed;
        GitHead head = GitReferenceReader.ReadHead(location);
        return new GitRepositorySummary(state, KindOf(head), head.IsUnborn ? null : head.BranchName);
    }

    private static bool IsTopOf(GitRepositoryLocation location, string directory) =>
        string.Equals(location.WorkTreeDirectory, directory, StringComparison.Ordinal)
        || string.Equals(location.GitDirectory, directory, StringComparison.Ordinal);

    private static bool IsGitDirectory(GitRepositoryLocation location) =>
        File.Exists(Path.Combine(location.GitDirectory, "HEAD"))
        && Directory.Exists(Path.Combine(location.CommonDirectory, "objects"))
        && Directory.Exists(Path.Combine(location.CommonDirectory, "refs"));

    private static GitRepositoryBranchKind KindOf(GitHead head)
    {
        if (head.IsDetached)
        {
            return GitRepositoryBranchKind.Detached;
        }

        if (head.IsUnborn)
        {
            return GitRepositoryBranchKind.None;
        }

        return head.BranchName is "main" or "master" ? GitRepositoryBranchKind.MainOrMaster : GitRepositoryBranchKind.Other;
    }
}
