namespace Snip.Eza.Git.Repos;

/// <summary>What eza's --git-repos branch column shows, which also decides its colour.</summary>
public enum GitRepositoryBranchKind
{
    /// <summary>No branch: the entry is not a repository, or its branch has no commit yet. eza prints "-" in dark grey (ESC[1;90m).</summary>
    None,

    /// <summary>HEAD names the branch "main" or "master": eza prints the name in green (ESC[32m).</summary>
    MainOrMaster,

    /// <summary>HEAD names any other branch: eza prints the name in yellow (ESC[33m).</summary>
    Other,

    /// <summary>HEAD holds a commit id: eza prints "HEAD" in yellow (ESC[33m).</summary>
    Detached,
}
