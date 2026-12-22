using System.Buffers.Binary;

namespace Snip.Csvkit.Arguments.Input.Decompression;

/// <summary>An xz block's header (liblzma 5.8.4's <c>block_header_decoder.c</c>).</summary>
/// <param name="CompressedSize">The size of the block's compressed data, when the header gives it.</param>
/// <param name="UncompressedSize">The size of the block's decompressed data, when the header gives it.</param>
/// <param name="WindowSize">The most bytes back an LZMA2 match may copy from.</param>
internal sealed record XzBlockHeader(long? CompressedSize, long? UncompressedSize, uint WindowSize)
{
    private const int ReservedFlags = 0x3C;
    private const int CompressedSizeFlag = 0x40;
    private const int UncompressedSizeFlag = 0x80;
    private const long Lzma2FilterId = 0x21;
    private const long FirstOtherFilterId = 0x03;
    private const long LastOtherFilterId = 0x0B;
    private const long FirstReservedFilterId = 1L << 62;

    /// <summary>Reads a header whose CRC-32 has not been checked yet.</summary>
    /// <param name="header">The whole header, its size byte and CRC-32 included.</param>
    internal static XzBlockHeader Read(ReadOnlySpan<byte> header)
    {
        ReadOnlySpan<byte> fields = header[..^4];
        if (ReflectedCrc.Crc32.Compute(fields) != BinaryPrimitives.ReadUInt32LittleEndian(header[^4..]))
        {
            throw CompressedDataErrors.CorruptLzmaData();
        }

        return ReadFields(new Queue<byte>(fields[1..].ToArray()));
    }

    private static XzBlockHeader ReadFields(Queue<byte> fields)
    {
        byte flags = fields.Dequeue();
        ThrowUnlessSupported((flags & ReservedFlags) == 0);
        long? compressedSize = (flags & CompressedSizeFlag) == 0 ? null : ReadInteger(fields);
        long? uncompressedSize = (flags & UncompressedSizeFlag) == 0 ? null : ReadInteger(fields);
        uint windowSize = ReadFilters(fields, (flags & 3) + 1);
        ThrowUnlessSupported(fields.All(padding => padding == 0));
        return new XzBlockHeader(compressedSize, uncompressedSize, windowSize);
    }

    /// <summary>Reads the filters, of which snip decodes LZMA2 alone, and gives LZMA2's window size.</summary>
    private static uint ReadFilters(Queue<byte> fields, int count)
    {
        long otherId = 0;
        for (int index = 1; index < count; index++)
        {
            (otherId, _) = ReadFilter(fields);
            ThrowUnlessSupported(otherId is >= FirstOtherFilterId and <= LastOtherFilterId);
        }

        (long lastId, byte[] properties) = ReadFilter(fields);
        ThrowUnlessSupported(lastId == Lzma2FilterId);
        uint windowSize = ReadWindowSize(properties);
        return count == 1 ? windowSize : throw CompressedDataErrors.UnportedXzFilter(otherId);
    }

    private static uint ReadWindowSize(byte[] lzma2Properties)
    {
        ThrowUnlessSupported(lzma2Properties.Length == 1 && lzma2Properties[0] <= 40);
        int size = lzma2Properties[0];
        return size == 40 ? uint.MaxValue : (2u | (uint)(size & 1)) << ((size / 2) + 11);
    }

    private static (long Id, byte[] Properties) ReadFilter(Queue<byte> fields)
    {
        long id = ReadInteger(fields);
        if (id >= FirstReservedFilterId)
        {
            throw CompressedDataErrors.CorruptLzmaData();
        }

        long size = ReadInteger(fields);
        if (size > fields.Count)
        {
            throw CompressedDataErrors.CorruptLzmaData();
        }

        byte[] properties = new byte[size];
        for (int index = 0; index < size; index++)
        {
            properties[index] = fields.Dequeue();
        }

        return (id, properties);
    }

    private static long ReadInteger(Queue<byte> fields) =>
        XzVariableLengthInteger.Read(() => fields.TryDequeue(out byte next) ? next : throw CompressedDataErrors.CorruptLzmaData());

    private static void ThrowUnlessSupported(bool isSupported)
    {
        if (!isSupported)
        {
            throw CompressedDataErrors.UnsupportedLzmaOptions();
        }
    }
}
