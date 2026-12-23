using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Snip.Decompression.Xz;

/// <summary>
/// The sizes of an xz stream's blocks as a count, two totals and a hash, as liblzma 5.8.4's <c>index_hash.c</c> keeps
/// them, so that a stream of any number of blocks takes the same memory.
/// </summary>
internal sealed class XzBlockSizes : IDisposable
{
    private readonly IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    private long totalUnpaddedSize;
    private long totalUncompressedSize;

    /// <summary>Gets how many blocks have been added.</summary>
    internal long Count { get; private set; }

    /// <summary>Adds a block.</summary>
    /// <param name="unpaddedSize">The size of its header, compressed data and integrity check.</param>
    /// <param name="uncompressedSize">The size of its decompressed data.</param>
    internal void Add(long unpaddedSize, long uncompressedSize)
    {
        Span<byte> sizes = stackalloc byte[2 * sizeof(long)];
        BinaryPrimitives.WriteInt64LittleEndian(sizes, unpaddedSize);
        BinaryPrimitives.WriteInt64LittleEndian(sizes[sizeof(long)..], uncompressedSize);
        hash.AppendData(sizes);
        totalUnpaddedSize += unpaddedSize;
        totalUncompressedSize += uncompressedSize;
        Count++;
    }

    /// <summary>Whether the blocks added so far are already larger in total than all of <paramref name="other"/>.</summary>
    /// <param name="other">The sizes to compare with.</param>
    internal bool Exceeds(XzBlockSizes other) =>
        totalUnpaddedSize > other.totalUnpaddedSize || totalUncompressedSize > other.totalUncompressedSize;

    /// <summary>Whether the same sizes were added to <paramref name="other"/> in the same order.</summary>
    /// <param name="other">The sizes to compare with.</param>
    internal bool Matches(XzBlockSizes other) => hash.GetCurrentHash().AsSpan().SequenceEqual(other.hash.GetCurrentHash());

    /// <inheritdoc/>
    public void Dispose() => hash.Dispose();
}
