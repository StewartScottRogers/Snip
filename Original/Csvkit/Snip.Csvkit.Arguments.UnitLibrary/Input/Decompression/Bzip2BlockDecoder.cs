namespace Snip.Csvkit.Arguments.Input.Decompression;

/// <summary>
/// Decodes bzip2 blocks as libbz2 1.0.8 does: Huffman codes, zero runs and move-to-front, the inverse
/// Burrows-Wheeler transform, then the runs of four equal bytes and a count.
/// </summary>
internal sealed class Bzip2BlockDecoder
{
    private const int RunB = 1;
    private const int MaximumRunWeight = 2 * 1024 * 1024;

    /// <summary>Each entry's low 8 bits are a byte of the transformed block, its high 24 the index of the entry that follows it.</summary>
    private uint[] transform = [];

    /// <summary>Decodes a block, from the CRC after its magic number on.</summary>
    /// <param name="bits">The compressed bits.</param>
    /// <param name="blockSize">The stream's block size in bytes, at most 900,000.</param>
    /// <param name="output">Receives the decompressed bytes.</param>
    /// <returns>The block's CRC, which matches the decompressed bytes.</returns>
    internal uint DecodeBlock(Bzip2BitReader bits, int blockSize, DecompressedOutput output)
    {
        uint storedCrc = bits.ReadUInt32();
        bool isRandomised = bits.ReadBit();
        int origin = bits.ReadBits(24);
        int length = ReadTransformedBlock(Bzip2BlockTables.Read(bits), blockSize);
        if (origin >= length)
        {
            throw CompressedDataErrors.InvalidBzip2Data();
        }

        LinkTransform(length);
        int start = output.Length;
        WriteBlock(origin, length, isRandomised ? new Bzip2Randomisation() : null, output);
        return Bzip2Crc.Compute(output.WrittenSince(start)) == storedCrc ? storedCrc : throw CompressedDataErrors.InvalidBzip2Data();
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
                throw CompressedDataErrors.InvalidBzip2Data();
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
                throw CompressedDataErrors.InvalidBzip2Data();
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

    private void WriteBlock(int origin, int length, Bzip2Randomisation? randomisation, DecompressedOutput output)
    {
        uint entry = transform[origin];
        int equalBytes = 0;
        byte previous = 0;
        for (int index = 0; index < length; index++)
        {
            entry = transform[entry >> 8];
            byte value = (byte)(entry ^ (randomisation?.NextMask() ?? 0));
            if (equalBytes == 4)
            {
                output.WriteRepeated(previous, value);
                equalBytes = 0;
                continue;
            }

            output.Write(value);
            equalBytes = value == previous ? equalBytes + 1 : 1;
            previous = value;
        }
    }
}
