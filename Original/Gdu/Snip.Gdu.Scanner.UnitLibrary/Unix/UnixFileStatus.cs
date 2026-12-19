namespace Snip.Gdu.Scanner.Unix;

/// <summary>The fields gdu reads from an entry's <c>lstat</c> on Linux and macOS.</summary>
/// <param name="Device">The device the entry lives on (<c>st_dev</c>).</param>
/// <param name="Inode">The entry's inode number (<c>st_ino</c>).</param>
/// <param name="LinkCount">How many hard links the entry has (<c>st_nlink</c>).</param>
/// <param name="Size">The entry's size in bytes (<c>st_size</c>).</param>
/// <param name="AllocatedBlocks">The 512-byte blocks allocated to it (<c>st_blocks</c>).</param>
internal readonly record struct UnixFileStatus(ulong Device, ulong Inode, long LinkCount, long Size, long AllocatedBlocks)
{
    /// <summary>The unit <c>st_blocks</c> counts in on Linux and macOS.</summary>
    public const long BlockUnit = 512;

    /// <summary>Gets the bytes the entry occupies on disk, as gdu reports it: allocated blocks times 512.</summary>
    public long DiskUsage => AllocatedBlocks * BlockUnit;
}
