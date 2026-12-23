namespace Snip.Gdu.Scanner.Unix;

/// <summary>The fields gdu reads from an entry's <c>lstat</c> on Linux and macOS.</summary>
/// <param name="Device">The device the entry lives on (<c>st_dev</c>).</param>
/// <param name="Inode">The entry's inode number (<c>st_ino</c>).</param>
/// <param name="LinkCount">How many hard links the entry has (<c>st_nlink</c>).</param>
/// <param name="Size">The entry's size in bytes (<c>st_size</c>).</param>
/// <param name="AllocatedBlocks">The 512-byte blocks allocated to it (<c>st_blocks</c>).</param>
internal readonly record struct UnixFileStatus(ulong Device, ulong Inode, long LinkCount, long Size, long AllocatedBlocks)
{
    private const uint FileTypeMask = 0xF000;
    private const uint RegularFileType = 0x8000;
    private const uint CompressedFlag = 0x20;

    /// <summary>The unit <c>st_blocks</c> counts in on Linux and macOS.</summary>
    public const long BlockUnit = 512;

    /// <summary>Gets the entry's type and permissions (<c>st_mode</c>).</summary>
    public uint Mode { get; init; }

    /// <summary>Gets macOS's file flags (<c>st_flags</c>), 0 on Linux.</summary>
    public uint Flags { get; init; }

    /// <summary>Gets a value indicating whether it is a regular file: no directory, link, pipe, socket or device.</summary>
    public bool IsRegularFile => (Mode & FileTypeMask) == RegularFileType;

    /// <summary>Gets a value indicating whether macOS keeps the file compressed (<c>UF_COMPRESSED</c>).</summary>
    public bool IsCompressed => (Flags & CompressedFlag) != 0;

    /// <summary>Gets the bytes the entry occupies on disk, as gdu reports it: allocated blocks times 512.</summary>
    public long DiskUsage => AllocatedBlocks * BlockUnit;
}
