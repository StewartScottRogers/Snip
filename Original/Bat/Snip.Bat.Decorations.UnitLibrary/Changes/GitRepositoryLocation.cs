namespace Snip.Bat.Decorations.Changes;

/// <summary>
/// Where a Git repository's working tree, Git directory and shared object directory are.
/// </summary>
/// <param name="WorkTree">The working tree's full path (the directory holding <c>.git</c>).</param>
/// <param name="GitDirectory">The Git directory, which holds this working tree's <c>index</c>.</param>
/// <param name="CommonDirectory">The directory holding <c>objects</c>: the Git directory, or a linked worktree's main one.</param>
public sealed record GitRepositoryLocation(string WorkTree, string GitDirectory, string CommonDirectory);
