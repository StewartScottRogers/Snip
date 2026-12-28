namespace Snip.Eza.Metadata.Reading;

/// <summary>The numbers <c>lstat</c> gives about one entry on Linux or macOS, before they become <see cref="EntryMetadata"/>.</summary>
/// <param name="Mode">The <c>st_mode</c> word: file type and permission bits.</param>
/// <param name="UserId">The owning user's ID.</param>
/// <param name="GroupId">The owning group's ID.</param>
/// <param name="Size">The length in bytes.</param>
/// <param name="Inode">The inode number.</param>
/// <param name="DeviceNumber">The <c>st_rdev</c> of a device, in the platform's own encoding.</param>
internal readonly record struct UnixRawStatus(int Mode, uint UserId, uint GroupId, long Size, ulong Inode, ulong DeviceNumber)
{
    /// <summary>Gets the last modification time, or null for one no date can hold.</summary>
    public DateTimeOffset? Modified { get; init; }

    /// <summary>Gets the last access time, or null for one no date can hold.</summary>
    public DateTimeOffset? Accessed { get; init; }

    /// <summary>Gets the last status change time, or null for one no date can hold.</summary>
    public DateTimeOffset? Changed { get; init; }

    /// <summary>Gets the birth time, or null when the file system records none that a date can hold.</summary>
    public DateTimeOffset? Created { get; init; }

    /// <summary>Gets the hard link count, or null where this processor's <c>struct stat</c> layout is not known.</summary>
    public long? LinkCount { get; init; }

    /// <summary>Gets the <c>st_blocks</c> count of 512-byte blocks, or null where the layout is not known.</summary>
    public long? Blocks { get; init; }
}
