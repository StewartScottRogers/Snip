namespace Snip.Fd.Filters;

/// <summary>
/// What fd's filters need to know about one walked entry. The command fills it from the walk; the
/// filters never touch the file system themselves.
/// </summary>
/// <param name="Name">The entry's file name, the last component of its path.</param>
/// <param name="Kind">What kind of entry it is.</param>
/// <param name="Length">The length in bytes of a regular file, or of an entry that leads to one; null for anything else, or when it was not read.</param>
/// <param name="LastWriteTime">When it was last modified; null when it was not read or cannot be, which meets no time constraint.</param>
/// <param name="IsExecutable">Whether the platform counts it executable (fd's <c>-t x</c>).</param>
/// <param name="IsEmpty">Whether it is an empty file or a directory with no entries (fd's <c>-t e</c>).</param>
public sealed record FilterEntry(
    string Name,
    EntryKind Kind,
    long? Length,
    DateTimeOffset? LastWriteTime,
    bool IsExecutable,
    bool IsEmpty)
{
    /// <summary>The whole path the pattern is matched against (fd's <c>-p</c>), or null to match it against <see cref="Name"/>.</summary>
    public string? SearchedPath { get; init; }

    /// <summary>The id of the user who owns it (fd's <c>-o user</c>), or null when unknown.</summary>
    public uint? UserId { get; init; }

    /// <summary>The id of the group that owns it (fd's <c>-o :group</c>), or null when unknown.</summary>
    public uint? GroupId { get; init; }
}
