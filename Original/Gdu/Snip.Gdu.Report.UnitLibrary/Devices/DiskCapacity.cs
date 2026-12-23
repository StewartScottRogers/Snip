using System.Buffers.Binary;

namespace Snip.Gdu.Report.Devices;

/// <summary>How large a mounted file system is, as gdu counts it: its blocks times its block size.</summary>
/// <param name="Size">The bytes it holds.</param>
/// <param name="Free">The bytes a user without privileges may still write.</param>
public readonly record struct DiskCapacity(long Size, long Free)
{
    /// <summary>The bytes to pass <c>statfs</c>: more than either system's structure (macOS's is 2,168).</summary>
    internal const int StatFsBufferLength = 4096;

    /// <summary>Gets the bytes that are not free, which count those kept for the system.</summary>
    public long Used => Size - Free;

    /// <summary>Reads a filled Linux <c>struct statfs</c> of a 64-bit process.</summary>
    /// <param name="buffer">The structure's bytes.</param>
    /// <returns>The capacity.</returns>
    internal static DiskCapacity FromLinuxStatFs(ReadOnlySpan<byte> buffer) =>
        FromBlocks(BinaryPrimitives.ReadInt64LittleEndian(buffer[8..]), buffer[16..]);

    /// <summary>Reads a filled macOS <c>struct statfs</c> with 64-bit inodes.</summary>
    /// <param name="buffer">The structure's bytes.</param>
    /// <returns>The capacity.</returns>
    internal static DiskCapacity FromMacOsStatFs(ReadOnlySpan<byte> buffer) =>
        FromBlocks(BinaryPrimitives.ReadUInt32LittleEndian(buffer), buffer[8..]);

    // Both keep f_blocks, f_bfree and f_bavail in a row, 8 bytes each; gdu reads the first and the last.
    private static DiskCapacity FromBlocks(long blockSize, ReadOnlySpan<byte> counts) => new(
        blockSize * BinaryPrimitives.ReadInt64LittleEndian(counts),
        blockSize * BinaryPrimitives.ReadInt64LittleEndian(counts[16..]));
}
