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

    /// <summary>Gets the extended attributes; none on Windows, or when they were not read.</summary>
    public IReadOnlyList<ExtendedAttribute> ExtendedAttributes { get; init; } = [];

    /// <summary>
    /// Gets whether <see cref="Length"/> and <see cref="AllocatedBytes"/> are the totals of everything in a directory
    /// (<c>--total-size</c>) rather than the directory's own.
    /// </summary>
    public bool HoldsTotals { get; init; }

    /// <summary>Gets whether this is a symbolic link shown by its target (<c>-X</c>) that has none.</summary>
    public bool IsBrokenLink { get; init; }

    /// <summary>Gets the kind of the target a symbolic link is shown by off Windows (<c>-X</c>), or null for the entry's own.</summary>
    public EntryKind? TargetKind { get; init; }

    /// <summary>Gets the length of the target a symbolic link is shown by off Windows (<c>-X</c>), or null for the entry's own.</summary>
    public long? TargetLength { get; init; }

    /// <summary>Gets the kind that decides what the size and blocksize columns show: the target's under <c>-X</c>, else the entry's own.</summary>
    public EntryKind SizedKind => TargetKind ?? Kind;

    /// <summary>
    /// Gets the bytes the size column shows, or null for <c>-</c>: a file's length, a directory's total, or a Windows
    /// symbolic link's own length, which eza 0.23.5 shows there (measured: <c>0</c>) but not on Linux.
    /// </summary>
    public long? ShownBytes
    {
        get
        {
            if (SizedKind == EntryKind.File)
            {
                return TargetLength ?? Length;
            }

            return HoldsTotals || (Kind == EntryKind.Symlink && WindowsAttributes is not null) ? Length : null;
        }
    }

    /// <summary>Gets the bytes the blocksize column shows, or null for <c>-</c>.</summary>
    public long? ShownBlocks => HoldsTotals || SizedKind == EntryKind.File ? AllocatedBytes : null;

    /// <summary>
    /// Returns a symbolic link's metadata as <c>-X</c>/<c>--dereference</c> shows it. Measured on eza 0.23.5: the times come
    /// from the target, and off Windows its permissions, owners, size and blocks too; the kind, link count and inode, and the
    /// length <c>-s size</c> sorts by, stay the link's. A broken link has none of the target's facts.
    /// </summary>
    /// <param name="target">The target's metadata, or null when the link is broken.</param>
    /// <returns>The metadata to show.</returns>
    public EntryMetadata ShownByTarget(EntryMetadata? target)
    {
        EntryMetadata facts = target ?? new EntryMetadata(Kind, Length);
        EntryMetadata dated = this with
        {
            IsBrokenLink = target is null,
            Modified = facts.Modified,
            Accessed = facts.Accessed,
            Changed = facts.Changed,
            Created = facts.Created,
        };
        return WindowsAttributes is not null ? dated : dated with
        {
            TargetKind = target?.Kind,
            TargetLength = target?.Length,
            UnixMode = facts.UnixMode,
            AllocatedBytes = facts.AllocatedBytes,
            UserId = facts.UserId,
            UserName = facts.UserName,
            GroupId = facts.GroupId,
            GroupName = facts.GroupName,
            DeviceMajor = facts.DeviceMajor,
            DeviceMinor = facts.DeviceMinor,
        };
    }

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
