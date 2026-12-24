namespace Snip.Eza.Git.Status;

/// <summary>One directory of a working tree as git looks at it.</summary>
/// <param name="Kind">How git looks at it.</param>
/// <param name="IsIgnored">Whether a pattern ignores it, even though git goes through it for the tracked paths in it.</param>
internal readonly record struct GitFolder(GitFolderKind Kind, bool IsIgnored);
