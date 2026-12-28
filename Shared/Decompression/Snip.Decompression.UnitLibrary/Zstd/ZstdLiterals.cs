namespace Snip.Decompression.Zstd;

/// <summary>
/// Reads a compressed block's literals section (RFC 8878, 3.1.1.3.1), and keeps the frame's Huffman table for the blocks that
/// use it again.
/// </summary>
internal sealed class ZstdLiterals
{
    private const int Raw = 0;
    private const int RunLength = 1;
    private const int WithoutTable = 3;
    private const int JumpTableSize = 6;

    private ZstdHuffmanTable? table;

    /// <summary>Reads the section at the block's start.</summary>
    /// <param name="block">The block.</param>
    /// <param name="largest">The most literals the block may have.</param>
    /// <param name="consumed">How many bytes the section takes.</param>
    /// <returns>The literals.</returns>
    /// <exception cref="CompressedDataException">The section is damaged.</exception>
    internal ReadOnlyMemory<byte> Read(ReadOnlyMemory<byte> block, int largest, out int consumed)
    {
        ThrowIf(block.IsEmpty);
        int first = block.Span[0];
        int type = first & 3;
        int format = (first >> 2) & 3;
        return type <= RunLength ? ReadPlain(block, type, format, largest, out consumed) : ReadCompressed(block, type, format, largest, out consumed);
    }

    private static ReadOnlyMemory<byte> ReadPlain(ReadOnlyMemory<byte> block, int type, int format, int largest, out int consumed)
    {
        // Formats 0 and 2 are one byte of header, with a count of five bits.
        int headerSize = (format & 1) == 0 ? 1 : (format + 3) / 2;
        int count = (int)(ReadHeader(block, headerSize) >> (headerSize == 1 ? 3 : 4));
        consumed = headerSize + (type == Raw ? count : 1);
        ThrowIf(count > largest || consumed > block.Length);
        return type == Raw ? block.Slice(headerSize, count) : Repeat(block.Span[headerSize], count);
    }

    private static byte[] Repeat(byte value, int count)
    {
        byte[] repeated = new byte[count];
        repeated.AsSpan().Fill(value);
        return repeated;
    }

    private static ulong ReadHeader(ReadOnlyMemory<byte> block, int size)
    {
        ThrowIf(block.Length < size);
        ulong value = 0;
        for (int index = size - 1; index >= 0; index--)
        {
            value = (value << 8) | block.Span[index];
        }

        return value;
    }

    private static void ThrowIf(bool isDamaged)
    {
        if (isDamaged)
        {
            throw CompressedDataException.Corrupt();
        }
    }

    /// <summary>One stream, or three of a quarter of the literals each, rounded up, and one of the rest, after their sizes.</summary>
    private static void DecodeStreams(ZstdHuffmanTable table, ReadOnlyMemory<byte> data, Span<byte> literals, bool isSingle)
    {
        if (isSingle)
        {
            table.Decode(data, literals);
            return;
        }

        int quarter = (literals.Length + 3) / 4;
        ThrowIf(data.Length < JumpTableSize || literals.Length < 3 * quarter);
        int start = JumpTableSize;
        for (int stream = 0; stream < 3; stream++)
        {
            int size = data.Span[2 * stream] | (data.Span[(2 * stream) + 1] << 8);
            ThrowIf(size > data.Length - start);
            table.Decode(data.Slice(start, size), literals.Slice(stream * quarter, quarter));
            start += size;
        }

        table.Decode(data[start..], literals[(3 * quarter)..]);
    }

    private ReadOnlyMemory<byte> ReadCompressed(ReadOnlyMemory<byte> block, int type, int format, int largest, out int consumed)
    {
        int headerSize = Math.Max(3, format + 2);
        int sizeBits = (headerSize * 4) - 2;
        ulong header = ReadHeader(block, headerSize) >> 4;
        int mask = (1 << sizeBits) - 1;
        int count = (int)header & mask;
        int compressedSize = (int)(header >> sizeBits) & mask;
        consumed = headerSize + compressedSize;
        ThrowIf(count > largest || consumed > block.Length);
        ReadOnlyMemory<byte> data = block.Slice(headerSize, compressedSize);
        if (type != WithoutTable)
        {
            table = ZstdHuffmanTable.Read(data, out int tableSize);
            data = data[tableSize..];
        }

        byte[] literals = new byte[count];
        DecodeStreams(table ?? throw CompressedDataException.Corrupt(), data, literals, format == 0);
        return literals;
    }
}
