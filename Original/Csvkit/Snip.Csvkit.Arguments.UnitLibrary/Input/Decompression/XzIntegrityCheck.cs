using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Snip.Csvkit.Arguments.Input.Decompression;

/// <summary>The integrity check after each block of an xz stream, chosen by the ID in the stream's header.</summary>
internal static class XzIntegrityCheck
{
    private const int Crc32Id = 1;
    private const int Crc64Id = 4;
    private const int Sha256Id = 10;

    /// <summary>The size of the check with <paramref name="id"/>, known also for the IDs the format reserves.</summary>
    /// <param name="id">The check's ID, 0 to 15.</param>
    internal static int Size(int id) => id == 0 ? 0 : 4 << ((id - 1) / 3);

    /// <summary>Whether <paramref name="stored"/> is the check of <paramref name="data"/>. As in Python, a check with a reserved ID passes unverified.</summary>
    /// <param name="id">The check's ID.</param>
    /// <param name="data">The block's decompressed bytes.</param>
    /// <param name="stored">The check in the file.</param>
    internal static bool Matches(int id, ReadOnlySpan<byte> data, ReadOnlySpan<byte> stored) => id switch
    {
        Crc32Id => ReflectedCrc.Crc32.Compute(data) == BinaryPrimitives.ReadUInt32LittleEndian(stored),
        Crc64Id => ReflectedCrc.Crc64.Compute(data) == BinaryPrimitives.ReadUInt64LittleEndian(stored),
        Sha256Id => stored.SequenceEqual(SHA256.HashData(data)),
        _ => true,
    };
}
