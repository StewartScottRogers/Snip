namespace Snip.Eza.Git.Repos;

/// <summary>The two values eza 0.23.5's --git-repos column shows for one entry: the repository's state and its branch.</summary>
/// <param name="State">Whether the entry is a repository's top, and whether that repository has changes.</param>
/// <param name="BranchKind">What the branch column shows.</param>
/// <param name="BranchName">The branch HEAD names, or <see langword="null"/> when <paramref name="BranchKind"/> is not <see cref="GitRepositoryBranchKind.MainOrMaster"/> or <see cref="GitRepositoryBranchKind.Other"/>.</param>
public sealed record GitRepositorySummary(GitRepositoryState State, GitRepositoryBranchKind BranchKind, string? BranchName)
{
    /// <summary>Gets the summary of an entry that is not the top of a repository's working tree, shown "- -".</summary>
    public static GitRepositorySummary NotRepository { get; } = new(GitRepositoryState.NotRepository, GitRepositoryBranchKind.None, null);

    /// <summary>Gets the state character eza prints: "-" outside a repository, "|" for a clean one, "+" for a changed one.</summary>
    public string StateText => State switch
    {
        GitRepositoryState.Clean => "|",
        GitRepositoryState.Changed => "+",
        _ => "-",
    };

    /// <summary>Gets the branch text eza prints, before padding: the branch name, "HEAD" when detached, or "-".</summary>
    public string BranchText => BranchKind switch
    {
        GitRepositoryBranchKind.Detached => "HEAD",
        GitRepositoryBranchKind.None => "-",
        _ => BranchName!,
    };
}
