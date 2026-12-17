namespace Snip.Eza.Git.Objects;

/// <summary>What a repository's HEAD points at.</summary>
/// <param name="BranchName">The branch HEAD names ("main" for refs/heads/main), or <see langword="null"/> when HEAD is detached.</param>
/// <param name="CommitId">The commit HEAD resolves to, or <see langword="null"/> when its branch is unborn (has no commit yet).</param>
public sealed record GitHead(string? BranchName, string? CommitId)
{
    /// <summary>Gets a value indicating whether HEAD holds a commit id rather than naming a branch.</summary>
    public bool IsDetached => BranchName is null;

    /// <summary>Gets a value indicating whether HEAD names a branch that has no commit yet.</summary>
    public bool IsUnborn => CommitId is null;
}
