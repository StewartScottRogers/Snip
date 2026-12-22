namespace Snip.Csvkit.Arguments.Input.Decompression;

/// <summary>One of a bzip2 block's canonical Huffman codes.</summary>
internal sealed class Bzip2HuffmanCode
{
    private const int MaximumLength = 20;

    private readonly int[] countOfLength = new int[MaximumLength + 1];
    private readonly int[] firstCodeOfLength = new int[MaximumLength + 1];
    private readonly int[] firstIndexOfLength = new int[MaximumLength + 1];
    private readonly int[] symbolsByCode;
    private readonly int shortestLength;

    /// <summary>Creates the code from each symbol's code length.</summary>
    /// <param name="lengths">The lengths, each 1 to 20.</param>
    internal Bzip2HuffmanCode(ReadOnlySpan<byte> lengths)
    {
        shortestLength = MaximumLength;
        foreach (byte length in lengths)
        {
            countOfLength[length]++;
            shortestLength = Math.Min(shortestLength, length);
        }

        for (int length = 1; length <= MaximumLength; length++)
        {
            firstCodeOfLength[length] = (firstCodeOfLength[length - 1] + countOfLength[length - 1]) << 1;
            firstIndexOfLength[length] = firstIndexOfLength[length - 1] + countOfLength[length - 1];
        }

        symbolsByCode = new int[lengths.Length];
        int[] nextIndexOfLength = [.. firstIndexOfLength];
        for (int symbol = 0; symbol < lengths.Length; symbol++)
        {
            symbolsByCode[nextIndexOfLength[lengths[symbol]]++] = symbol;
        }
    }

    /// <summary>Reads one symbol; bits that are no symbol's code are bad data.</summary>
    /// <param name="bits">The compressed bits.</param>
    internal int ReadSymbol(Bzip2BitReader bits)
    {
        int code = bits.ReadBits(shortestLength);
        int length = shortestLength;
        while (code - firstCodeOfLength[length] >= countOfLength[length])
        {
            if (length == MaximumLength)
            {
                throw CompressedDataErrors.InvalidBzip2Data();
            }

            code = (code << 1) | bits.ReadBits(1);
            length++;
        }

        return symbolsByCode[firstIndexOfLength[length] + code - firstCodeOfLength[length]];
    }
}
