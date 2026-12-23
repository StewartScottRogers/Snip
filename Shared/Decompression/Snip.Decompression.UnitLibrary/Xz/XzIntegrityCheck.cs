using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Snip.Decompression.Xz;

/// <summary>The integrity check after a block of an xz stream, computed while the block is decompressed.</summary>
/// <param name="id">The check's ID in the stream's header, 0 to 15.</param>
internal sealed class XzIntegrityCheck(int id) : IDisposable
{
    private const int Crc32Id = 1;
    private const int Crc64Id = 4;
    private const int Sha256Id = 10;

    private readonly IncrementalHash? sha256 = id == Sha256Id ? IncrementalHash.CreateHash(HashAlgorithmName.SHA256) : null;
    private ulong crc;

    /// <summary>Gets the check's size in bytes, known also for the IDs the format reserves.</summary>
    internal int Size => id == 0 ? 0 : 4 << ((id - 1) / 3);

    /// <summary>Adds decompressed bytes to the check.</summary>
    /// <param name="bytes">The bytes.</param>
    internal void Append(ReadOnlySpan<byte> bytes)
    {
        switch (id)
        {
            case Crc32Id:
                crc = ReflectedCrc.Crc32.Append(crc, bytes);
                break;
            case Crc64Id:
                crc = ReflectedCrc.Crc64.Append(crc, bytes);
                break;
            default:
                sha256?.AppendData(bytes);
                break;
        }
    }

    /// <summary>Whether <paramref name="stored"/> is the check of the bytes added. As in liblzma, a check with a reserved ID passes unverified.</summary>
    /// <param name="stored">The check in the file.</param>
    internal bool Matches(ReadOnlySpan<byte> stored) => id switch
    {
        Crc32Id => crc == BinaryPrimitives.ReadUInt32LittleEndian(stored),
        Crc64Id => crc == BinaryPrimitives.ReadUInt64LittleEndian(stored),
        _ => sha256 is null || stored.SequenceEqual(sha256.GetCurrentHash()),
    };

    /// <inheritdoc/>
    public void Dispose() => sha256?.Dispose();
}
