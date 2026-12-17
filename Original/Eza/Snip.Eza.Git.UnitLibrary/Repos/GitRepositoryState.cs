namespace Snip.Eza.Git.Repos;

/// <summary>The state eza's --git-repos column shows for a directory.</summary>
public enum GitRepositoryState
{
    /// <summary>The entry is not the top of a repository's working tree: eza prints "-".</summary>
    NotRepository,

    /// <summary>The repository has no staged, unstaged or untracked (and not ignored) change: eza prints "|".</summary>
    Clean,

    /// <summary>The repository has at least one staged, unstaged or untracked (and not ignored) change: eza prints "+".</summary>
    Changed,
}
