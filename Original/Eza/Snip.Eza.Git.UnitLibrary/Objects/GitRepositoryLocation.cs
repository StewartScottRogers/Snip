namespace Snip.Eza.Git.Objects;

/// <summary>Where a repository lives on disk.</summary>
/// <param name="WorkTreeDirectory">The directory holding the .git folder or file: the top of the working tree.</param>
/// <param name="GitDirectory">The git directory: HEAD and the work tree's own files.</param>
/// <param name="CommonDirectory">The directory objects and shared refs live in: the git directory itself, or for a linked worktree the main repository's.</param>
public sealed record GitRepositoryLocation(string WorkTreeDirectory, string GitDirectory, string CommonDirectory);
