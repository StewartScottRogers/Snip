namespace Snip.Csvkit.Arguments.Input.Decompression;

/// <summary>The tables a bzip2 block starts with: the byte values it uses, its Huffman codes and the code each group of symbols uses.</summary>
/// <param name="UsedBytes">The byte values in the block, ascending.</param>
/// <param name="Symbols">Reads the symbols that follow the tables.</param>
internal sealed record Bzip2BlockTables(byte[] UsedBytes, Bzip2SymbolReader Symbols)
{
    private const int MaximumCodes = 6;

    /// <summary>A 900,000 byte block has at most 18,002 groups; libbz2 1.0.8 reads and ignores the selectors after them.</summary>
    private const int MaximumSelectors = 18002;

    /// <summary>Reads the tables.</summary>
    /// <param name="bits">The compressed bits.</param>
    internal static Bzip2BlockTables Read(Bzip2BitReader bits)
    {
        byte[] usedBytes = ReadUsedBytes(bits);
        int codeCount = bits.ReadBits(3);
        int selectorCount = bits.ReadBits(15);
        if (usedBytes.Length == 0 || codeCount is < 2 or > MaximumCodes || selectorCount == 0)
        {
            throw CompressedDataErrors.InvalidBzip2Data();
        }

        byte[] selectors = ReadSelectors(bits, codeCount, selectorCount);
        Bzip2HuffmanCode[] codes = ReadCodes(bits, codeCount, usedBytes.Length + 2);
        return new Bzip2BlockTables(usedBytes, new Bzip2SymbolReader(bits, codes, selectors));
    }

    private static byte[] ReadUsedBytes(Bzip2BitReader bits)
    {
        int usedRanges = bits.ReadBits(16);
        List<byte> usedBytes = [];
        for (int range = 0; range < 16; range++)
        {
            int used = (usedRanges & (0x8000 >> range)) == 0 ? 0 : bits.ReadBits(16);
            for (int index = 0; index < 16; index++)
            {
                if ((used & (0x8000 >> index)) != 0)
                {
                    usedBytes.Add((byte)((range * 16) + index));
                }
            }
        }

        return [.. usedBytes];
    }

    private static byte[] ReadSelectors(Bzip2BitReader bits, int codeCount, int selectorCount)
    {
        byte[] selectors = new byte[Math.Min(selectorCount, MaximumSelectors)];
        byte[] recentCodes = [0, 1, 2, 3, 4, 5];
        for (int index = 0; index < selectorCount; index++)
        {
            int rank = ReadSelectorRank(bits, codeCount);
            if (index < selectors.Length)
            {
                selectors[index] = MoveToFront.Take(recentCodes, rank);
            }
        }

        return selectors;
    }

    private static int ReadSelectorRank(Bzip2BitReader bits, int codeCount)
    {
        int rank = 0;
        while (bits.ReadBit())
        {
            rank++;
            if (rank == codeCount)
            {
                throw CompressedDataErrors.InvalidBzip2Data();
            }
        }

        return rank;
    }

    private static Bzip2HuffmanCode[] ReadCodes(Bzip2BitReader bits, int codeCount, int symbolCount)
    {
        Bzip2HuffmanCode[] codes = new Bzip2HuffmanCode[codeCount];
        for (int index = 0; index < codeCount; index++)
        {
            codes[index] = ReadCode(bits, symbolCount);
        }

        return codes;
    }

    private static Bzip2HuffmanCode ReadCode(Bzip2BitReader bits, int symbolCount)
    {
        byte[] lengths = new byte[symbolCount];
        int length = bits.ReadBits(5);
        for (int symbol = 0; symbol < symbolCount; symbol++)
        {
            length = ReadCodeLength(bits, length);
            lengths[symbol] = (byte)length;
        }

        return new Bzip2HuffmanCode(lengths);
    }

    private static int ReadCodeLength(Bzip2BitReader bits, int length)
    {
        while (true)
        {
            if (length is < 1 or > 20)
            {
                throw CompressedDataErrors.InvalidBzip2Data();
            }

            if (!bits.ReadBit())
            {
                return length;
            }

            length += bits.ReadBit() ? -1 : 1;
        }
    }
}
