using Snip.Eza.Git.Configuration;
using Snip.Eza.Git.Files;
using Snip.Eza.Git.Objects;
using Snip.Eza.Git.Status;

namespace Snip.Eza.Git.Repos;

/// <summary>
/// Reads the --git-repos column eza 0.23.5 shows for a directory. A directory is a repository's top when it holds a
/// .git directory or a "gitdir:" file naming a git directory, or when it is itself the git directory of the repository
/// it sits in (a ".git" folder, whose working tree is its parent). The repository must be one eza opens
/// (<see cref="GitRepositoryFormat"/>). Anything else, a bare repository and a folder inside a working tree included, is shown "- -".
/// </summary>
public static class GitRepositorySummaryReader
{
    /// <summary>Returns the repository a directory is the top or the .git folder of.</summary>
    /// <param name="directory">The directory's path, full or relative to the current directory.</param>
    /// <returns>The repository, which need not be one that can be opened, or <see langword="null"/>.</returns>
    public static GitRepositoryLocation? Locate(string directory)
    {
        ArgumentNullException.ThrowIfNull(directory);
        string fullPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
        GitRepositoryLocation? location = GitRepositoryLocator.At(fullPath);
        return location is null && Path.GetFileName(fullPath) == ".git" ? GitRepositoryLocator.At(Path.GetDirectoryName(fullPath)!) : location;
    }

    /// <summary>
    /// Reads the summary --git-repos shows for a repository's directory. A repository whose status cannot be read, for a broken
    /// index, HEAD or object, is shown "- -" even when its branch can.
    /// </summary>
    /// <param name="location">The repository, as <see cref="Locate"/> found it.</param>
    /// <param name="userFiles">The files outside the repository that change how it is read.</param>
    /// <returns>The summary; <see cref="GitRepositorySummary.NotRepository"/> when eza does not open the repository or it is bare.</returns>
    public static GitRepositorySummary Read(GitRepositoryLocation location, GitUserFiles userFiles)
    {
        if (!GitRepositoryFormat.CanBeOpened(location, userFiles) || GitRepositoryFormat.IsBare(location))
        {
            return GitRepositorySummary.NotRepository;
        }

        try
        {
            GitRepositoryState state = GitRepositoryStatus.Open(location, userFiles).IsChanged(countsUntracked: true) ? GitRepositoryState.Changed : GitRepositoryState.Clean;
            return ReadBranch(location) with { State = state };
        }
        catch (Exception exception) when (GitUnreadable.Is(exception))
        {
            return GitRepositorySummary.NotRepository;
        }
    }

    /// <summary>
    /// Reads only the branch, all that --git-repos-no-status shows: neither the index nor the working tree is read, so it is
    /// quick in a large repository and answers when they are broken.
    /// </summary>
    /// <param name="location">The repository, as <see cref="Locate"/> found it.</param>
    /// <param name="userFiles">The files outside the repository that change how it is read.</param>
    /// <returns>A summary with the branch and no state; <see cref="GitRepositorySummary.NotRepository"/> when eza does not open the repository or its HEAD is broken.</returns>
    public static GitRepositorySummary ReadBranchAlone(GitRepositoryLocation location, GitUserFiles userFiles)
    {
        try
        {
            return GitRepositoryFormat.CanBeOpened(location, userFiles) ? ReadBranch(location) : GitRepositorySummary.NotRepository;
        }
        catch (Exception exception) when (GitUnreadable.Is(exception))
        {
            return GitRepositorySummary.NotRepository;
        }
    }

    private static GitRepositorySummary ReadBranch(GitRepositoryLocation location)
    {
        GitHead head = GitReferenceReader.ReadHead(location);
        GitRepositoryBranchKind kind = KindOf(head, location);
        bool isNamed = kind is GitRepositoryBranchKind.MainOrMaster or GitRepositoryBranchKind.Other;
        return GitRepositorySummary.NotRepository with { BranchKind = kind, BranchName = isNamed ? head.BranchName : null };
    }

    private static GitRepositoryBranchKind KindOf(GitHead head, GitRepositoryLocation location)
    {
        if (head.CommitId is not string commitId || LeadsToNoCommit(location, commitId))
        {
            return GitRepositoryBranchKind.None;
        }

        return head.IsDetached ? GitRepositoryBranchKind.Detached : KindOf(head.BranchName!);
    }

    private static GitRepositoryBranchKind KindOf(string branchName) =>
        branchName is "main" or "master" ? GitRepositoryBranchKind.MainOrMaster : GitRepositoryBranchKind.Other;

    // Measured: a commit that is missing or cannot be read still has its branch shown, a tag, tree or blob in its place none.
    private static bool LeadsToNoCommit(GitRepositoryLocation location, string id)
    {
        try
        {
            return GitObjectDatabase.Open(location).Read(id) is { } found && found.Type != GitObjectType.Commit;
        }
        catch (Exception exception) when (GitUnreadable.Is(exception))
        {
            return false;
        }
    }
}
