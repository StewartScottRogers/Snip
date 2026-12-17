namespace Snip.Eza.Metadata;

/// <summary>
/// The facts eza shows about one entry. Windows fills <see cref="WindowsAttributes"/>; Linux and macOS fill
/// <see cref="UnixMode"/>, the link count, inode, blocks and owners. A fact the platform does not give is null.
/// </summary>
/// <param name="Kind">The kind of entry.</param>
/// <param name="Length">The length in bytes (a regular file's size column).</param>
public sealed record EntryMetadata(EntryKind Kind, long Length)
{
    /// <summary>Gets when the contents were last modified.</summary>
    public DateTimeOffset? Modified { get; init; }

    /// <summary>Gets when the entry was last accessed.</summary>
    public DateTimeOffset? Accessed { get; init; }

    /// <summary>Gets when the entry's metadata last changed.</summary>
    public DateTimeOffset? Changed { get; init; }

    /// <summary>Gets when the entry was created.</summary>
    public DateTimeOffset? Created { get; init; }

    /// <summary>Gets the Windows file attributes, or null off Windows.</summary>
    public FileAttributes? WindowsAttributes { get; init; }

    /// <summary>Gets the Unix permission bits (with set-user-ID, set-group-ID and sticky), or null on Windows.</summary>
    public UnixFileMode? UnixMode { get; init; }

    /// <summary>Gets the number of hard links (<c>-H</c>), or null on Windows.</summary>
    public long? LinkCount { get; init; }

    /// <summary>Gets the inode number (<c>-i</c>), or null on Windows.</summary>
    public ulong? Inode { get; init; }

    /// <summary>Gets the bytes allocated on disk (<c>-S</c>), or null on Windows.</summary>
    public long? AllocatedBytes { get; init; }

    /// <summary>Gets the owning user's numeric ID, or null on Windows.</summary>
    public long? UserId { get; init; }

    /// <summary>Gets the owning user's name, or null when the ID has no name.</summary>
    public string? UserName { get; init; }

    /// <summary>Gets the owning group's numeric ID, or null on Windows.</summary>
    public long? GroupId { get; init; }

    /// <summary>Gets the owning group's name, or null when the ID has no name.</summary>
    public string? GroupName { get; init; }

    /// <summary>Gets a device's major number, shown in the size column of a device.</summary>
    public int DeviceMajor { get; init; }

    /// <summary>Gets a device's minor number, shown in the size column of a device.</summary>
    public int DeviceMinor { get; init; }

    /// <summary>Returns the timestamp <paramref name="field"/> names.</summary>
    /// <param name="field">Which timestamp.</param>
    /// <returns>The timestamp, or null when the platform does not give it.</returns>
    public DateTimeOffset? Timestamp(TimeField field) => field switch
    {
        TimeField.Accessed => Accessed,
        TimeField.Changed => Changed,
        TimeField.Created => Created,
        _ => Modified,
    };
}
