using System.Buffers.Binary;
using Snip.Decompression;

namespace Snip.Miller.Decompression;

/// <summary>Decodes zlib data (RFC 1950) as Go's <c>compress/zlib</c> does for mlr 6.24.0: one stream, and what follows it is not read.</summary>
public static class ZlibDecoder
{
    private const int LargestWindow = 7;

    /// <summary>The checksum of nothing, which stands for the only dictionary mlr has: an empty one.</summary>
    private const uint ChecksumOfNothing = 1;

    /// <summary>Reads the header, as Go's <c>NewReader</c> does, and decodes the rest as it is asked for.</summary>
    /// <param name="input">The compressed data.</param>
    /// <returns>The decompressed bytes in order, each segment valid until the next is asked for. At damaged data the error follows every byte before the damage.</returns>
    /// <exception cref="IOException">The data does not start with a zlib header, or needs a dictionary; the message is Go's.</exception>
    /// <exception cref="CompressedDataException">The data ends inside the header.</exception>
    public static IEnumerable<ReadOnlyMemory<byte>> Decode(CompressedInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        ushort header = BinaryPrimitives.ReadUInt16BigEndian(input.ReadBytes(2));
        bool isDeflate = ((header >> 8) & 0x0F) == 8 && header >> 12 <= LargestWindow;
        if (!isDeflate || header % 31 != 0)
        {
            throw new IOException("zlib: invalid header");
        }

        bool needsDictionary = (header & 0x20) != 0;
        if (needsDictionary && BinaryPrimitives.ReadUInt32BigEndian(input.ReadBytes(4)) != ChecksumOfNothing)
        {
            throw new IOException("zlib: invalid dictionary");
        }

        return DecodeData(input);
    }

    private static IEnumerable<ReadOnlyMemory<byte>> DecodeData(CompressedInput input)
    {
        uint checksum = ChecksumOfNothing;
        foreach (ReadOnlyMemory<byte> segment in new DeflateDecoder().DecodeStream(input))
        {
            checksum = Adler32.Append(checksum, segment.Span);
            yield return segment;
        }

        if (BinaryPrimitives.ReadUInt32BigEndian(input.ReadBytes(4)) != checksum)
        {
            throw new IOException("zlib: invalid checksum");
        }
    }
}
