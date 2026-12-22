namespace Snip.Csvkit.Arguments.Input.Decompression;

/// <summary>Reads LZMA match lengths, 2 to 273.</summary>
internal sealed class LzmaLengthDecoder
{
    private const int ShortestMatch = 2;
    private const int TreeSize = 8;
    private const int PositionStates = 16;

    private readonly ushort[] choices = new ushort[2];
    private readonly ushort[] low = new ushort[PositionStates * TreeSize];
    private readonly ushort[] middle = new ushort[PositionStates * TreeSize];
    private readonly ushort[] high = new ushort[256];

    /// <summary>Forgets what the lengths read so far taught it.</summary>
    internal void Reset()
    {
        choices.AsSpan().Fill(LzmaRangeDecoder.InitialProbability);
        low.AsSpan().Fill(LzmaRangeDecoder.InitialProbability);
        middle.AsSpan().Fill(LzmaRangeDecoder.InitialProbability);
        high.AsSpan().Fill(LzmaRangeDecoder.InitialProbability);
    }

    /// <summary>Reads a length.</summary>
    /// <param name="bits">The compressed bits.</param>
    /// <param name="positionState">The low bits of the position in the window.</param>
    internal int ReadLength(LzmaRangeDecoder bits, int positionState)
    {
        if (bits.ReadBit(ref choices[0]) == 0)
        {
            return ShortestMatch + bits.ReadTree(low.AsSpan(positionState * TreeSize, TreeSize));
        }

        return bits.ReadBit(ref choices[1]) == 0
            ? ShortestMatch + TreeSize + bits.ReadTree(middle.AsSpan(positionState * TreeSize, TreeSize))
            : ShortestMatch + (2 * TreeSize) + bits.ReadTree(high);
    }
}
