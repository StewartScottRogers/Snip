namespace Snip.Csvkit.Arguments.Input.Decompression;

/// <summary>Reads LZMA match distances: a slot, which gives the two highest bits, then the bits below them.</summary>
internal sealed class LzmaDistanceDecoder
{
    private const int LengthStates = 4;
    private const int SlotCount = 64;
    private const int FirstSlotWithLowBits = 4;
    private const int FirstSlotWithEvenBits = 14;
    private const int LargestLowTree = 32;
    private const int AlignBits = 4;

    private readonly ushort[] slots = new ushort[LengthStates * SlotCount];
    private readonly ushort[] lowBits = new ushort[FirstSlotWithEvenBits * LargestLowTree];
    private readonly ushort[] alignBits = new ushort[1 << AlignBits];

    /// <summary>Forgets what the distances read so far taught it.</summary>
    internal void Reset()
    {
        slots.AsSpan().Fill(LzmaRangeDecoder.InitialProbability);
        lowBits.AsSpan().Fill(LzmaRangeDecoder.InitialProbability);
        alignBits.AsSpan().Fill(LzmaRangeDecoder.InitialProbability);
    }

    /// <summary>Reads a distance: 0 for the last byte; <see cref="uint.MaxValue"/> marks the end of the data.</summary>
    /// <param name="bits">The compressed bits.</param>
    /// <param name="length">The match's length.</param>
    internal uint ReadDistance(LzmaRangeDecoder bits, int length)
    {
        int lengthState = Math.Min(length - 2, LengthStates - 1);
        int slot = bits.ReadTree(slots.AsSpan(lengthState * SlotCount, SlotCount));
        if (slot < FirstSlotWithLowBits)
        {
            return (uint)slot;
        }

        int lowBitCount = (slot >> 1) - 1;
        uint highBits = (2u | (uint)(slot & 1)) << lowBitCount;
        return slot < FirstSlotWithEvenBits
            ? highBits | bits.ReadReversedTree(lowBits.AsSpan(slot * LargestLowTree, 1 << lowBitCount))
            : highBits | (bits.ReadEvenBits(lowBitCount - AlignBits) << AlignBits) | bits.ReadReversedTree(alignBits);
    }
}
