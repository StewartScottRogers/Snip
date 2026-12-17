namespace Snip.Eza.Git.Objects;

/// <summary>One non-directory entry of a flattened tree.</summary>
/// <param name="Mode">The entry's mode, read as octal.</param>
/// <param name="BlobId">The id the entry points at (a blob, or a commit for a submodule), as 40 lowercase hex digits.</param>
public sealed record GitTreeFile(int Mode, string BlobId);
