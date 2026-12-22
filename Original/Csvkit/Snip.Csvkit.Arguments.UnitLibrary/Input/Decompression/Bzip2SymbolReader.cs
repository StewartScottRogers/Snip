namespace Snip.Csvkit.Arguments.Input.Decompression;

/// <summary>Reads a bzip2 block's symbols: each group of 50 in the Huffman code its selector names.</summary>
/// <param name="bits">The compressed bits.</param>
/// <param name="codes">The block's Huffman codes.</param>
/// <param name="selectors">The index of each group's code.</param>
internal sealed class Bzip2SymbolReader(Bzip2BitReader bits, Bzip2HuffmanCode[] codes, byte[] selectors)
{
    private const int GroupSize = 50;

    private Bzip2HuffmanCode code = codes[0];
    private int nextGroup;
    private int leftInGroup;

    /// <summary>Reads the next symbol; one past the last group is bad data.</summary>
    internal int ReadSymbol()
    {
        if (leftInGroup == 0)
        {
            StartGroup();
        }

        leftInGroup--;
        return code.ReadSymbol(bits);
    }

    private void StartGroup()
    {
        if (nextGroup == selectors.Length)
        {
            throw CompressedDataErrors.InvalidBzip2Data();
        }

        code = codes[selectors[nextGroup++]];
        leftInGroup = GroupSize;
    }
}
