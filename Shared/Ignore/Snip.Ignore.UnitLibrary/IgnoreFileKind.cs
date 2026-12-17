namespace Snip.Ignore;

/// <summary>One kind of ignore file a directory can hold.</summary>
/// <param name="FileName">The file's name in the directory, or null for a repository's <c>info/exclude</c>.</param>
/// <param name="IsGit">Whether it is one of git's, so that it needs a repository and stops at one.</param>
internal sealed record IgnoreFileKind(string? FileName, bool IsGit);
