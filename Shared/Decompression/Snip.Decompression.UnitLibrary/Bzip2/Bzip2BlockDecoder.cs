namespace Snip.Decompression.Bzip2;

/// <summary>
/// Decodes bzip2 blocks as libbz2 1.0.8 does: Huffman codes, zero runs and move-to-front, the inverse
/// Burrows-Wheeler transform, then the runs of four equal bytes and a count.
/// </summary>
internal sealed class Bzip2BlockDecoder
{
    private const int RunB = 1;
    private const int MaximumRunWeight = 2 * 1024 * 1024;
    private const int SegmentSize = 64 * 1024;

    private readonly byte[] segment = new byte[SegmentSize];

    /// <summary>Each entry's low 8 bits are a byte of the transformed block, its high 24 the index of the entry that follows it.</summary>
    private uint[] transform = [];

    /// <summary>Gets the CRC of the last block decoded to its end, which matched its bytes.</summary>
    internal uint Crc { get; private set; }

    /// <summary>Decodes a block, from the CRC after its magic number on.</summary>
    /// <param name="bits">The compressed bits.</param>
    /// <param name="blockSize">The stream's block size in bytes, at most 900,000.</param>
    /// <returns>The decompressed bytes in order, each segment valid until the next is asked for.</returns>
    internal IEnumerable<ReadOnlyMemory<byte>> DecodeBlock(Bzip2BitReader bits, int blockSize)
    {
        uint storedCrc = bits.ReadUInt32();
        Bzip2BlockText text = ReadText(bits, blockSize);
        uint crc = 0;
        for (int count = text.Read(segment); count > 0; count = text.Read(segment))
        {
            crc = Bzip2Crc.Append(crc, segment.AsSpan(0, count));
            yield return segment.AsMemory(0, count);
        }

        Crc = crc == storedCrc ? crc : throw CompressedDataException.Corrupt();
    }

    private Bzip2BlockText ReadText(Bzip2BitReader bits, int blockSize)
    {
        bool isRandomised = bits.ReadBit();
        int origin = bits.ReadBits(24);
        int length = ReadTransformedBlock(Bzip2BlockTables.Read(bits), blockSize);
        if (origin >= length)
        {
            throw CompressedDataException.Corrupt();
        }

        LinkTransform(length);
        return new Bzip2BlockText(transform, length, origin, isRandomised ? new Bzip2Randomisation() : null);
    }

    private int ReadTransformedBlock(Bzip2BlockTables tables, int blockSize)
    {
        if (transform.Length < blockSize)
        {
            transform = new uint[blockSize];
        }

        byte[] recentBytes = tables.UsedBytes;
        int endOfBlock = recentBytes.Length + 1;
        int length = 0;
        int symbol = tables.Symbols.ReadSymbol();
        while (symbol != endOfBlock)
        {
            int count = 1;
            int rank = symbol - 1;
            if (symbol <= RunB)
            {
                rank = 0;
                count = ReadRun(tables.Symbols, ref symbol);
            }
            else
            {
                symbol = tables.Symbols.ReadSymbol();
            }

            if (count > blockSize - length)
            {
                throw CompressedDataException.Corrupt();
            }

            transform.AsSpan(length, count).Fill(MoveToFront.Take(recentBytes, rank));
            length += count;
        }

        return length;
    }

    /// <summary>Reads a run length, a number in bijective base 2, from <paramref name="symbol"/> on, and leaves in it the symbol after the run.</summary>
    private static int ReadRun(Bzip2SymbolReader symbols, ref int symbol)
    {
        int count = 0;
        int weight = 1;
        while (symbol <= RunB)
        {
            if (weight == MaximumRunWeight)
            {
                throw CompressedDataException.Corrupt();
            }

            count += weight << symbol;
            weight *= 2;
            symbol = symbols.ReadSymbol();
        }

        return count;
    }

    private void LinkTransform(int length)
    {
        int[] next = new int[257];
        for (int index = 0; index < length; index++)
        {
            next[transform[index] + 1]++;
        }

        for (int value = 1; value < 256; value++)
        {
            next[value] += next[value - 1];
        }

        for (int index = 0; index < length; index++)
        {
            transform[next[transform[index] & 0xFF]++] |= (uint)index << 8;
        }
    }
}
