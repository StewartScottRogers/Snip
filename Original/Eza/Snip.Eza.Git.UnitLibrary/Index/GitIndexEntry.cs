namespace Snip.Eza.Git.Index;

/// <summary>One entry of a repository's git index (<c>.git/index</c>).</summary>
/// <param name="Path">The entry's path relative to the work tree, with <c>/</c> separators.</param>
/// <param name="Stage">The merge stage: 0 for a normal entry, 1 to 3 for a side of an unresolved conflict.</param>
/// <param name="Mode">The entry's mode as git stores it, such as octal 100644 for a regular file.</param>
/// <param name="BlobId">The entry's object id as lower-case hexadecimal.</param>
/// <param name="Size">The file size the index recorded, truncated to 32 bits as git stores it.</param>
/// <param name="ModifiedSeconds">The modification time the index recorded, in seconds since the Unix epoch.</param>
/// <param name="ModifiedNanoseconds">The nanosecond part of the modification time.</param>
public sealed record GitIndexEntry(
    string Path,
    int Stage,
    uint Mode,
    string BlobId,
    uint Size,
    long ModifiedSeconds,
    uint ModifiedNanoseconds)
{
    /// <summary>Gets a value indicating whether git was told not to compare the file, by assume-unchanged or skip-worktree.</summary>
    public bool IsTakenAsUnchanged { get; init; }
}
