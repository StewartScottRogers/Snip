namespace Snip.Csvkit.Arguments.Input.Decompression;

/// <summary>LZMA's range decoder: reads bits whose probabilities adapt to the bits read before.</summary>
/// <param name="input">The compressed file.</param>
internal sealed class LzmaRangeDecoder(CompressedInput input)
{
    /// <summary>A probability of one half, which every probability starts at.</summary>
    internal const ushort InitialProbability = ProbabilityTotal / 2;

    private const int ProbabilityTotal = 1 << 11;
    private const int ProbabilityShift = 5;
    private const uint SmallestRange = 1 << 24;

    private long inputEnd;
    private uint range;
    private uint code;

    /// <summary>Gets a value indicating whether the code is 0, as it is at the end of the data.</summary>
    internal bool IsFinished => code == 0;

    /// <summary>Starts on data at the input's position.</summary>
    /// <param name="end">The input position the data may not be read past.</param>
    internal void Start(long end)
    {
        inputEnd = end;
        range = uint.MaxValue;
        code = 0;
        if (ReadByte() != 0)
        {
            throw CompressedDataErrors.CorruptLzmaData();
        }

        for (int index = 0; index < 4; index++)
        {
            code = (code << 8) | ReadByte();
        }
    }

    /// <summary>Takes another byte of input when the range has become small.</summary>
    internal void Normalize()
    {
        if (range < SmallestRange)
        {
            range <<= 8;
            code = (code << 8) | ReadByte();
        }
    }

    /// <summary>Reads a bit and moves its probability towards it.</summary>
    /// <param name="probability">The probability of a 0, out of 2,048.</param>
    internal int ReadBit(ref ushort probability)
    {
        Normalize();
        uint bound = (range >> 11) * probability;
        if (code < bound)
        {
            range = bound;
            probability += (ushort)((ProbabilityTotal - probability) >> ProbabilityShift);
            return 0;
        }

        range -= bound;
        code -= bound;
        probability -= (ushort)(probability >> ProbabilityShift);
        return 1;
    }

    /// <summary>Reads bits that are 0 or 1 equally often, most significant first.</summary>
    /// <param name="count">How many bits.</param>
    internal uint ReadEvenBits(int count)
    {
        uint value = 0;
        for (int index = 0; index < count; index++)
        {
            Normalize();
            range >>= 1;
            uint bit = code >= range ? 1u : 0u;
            code -= range * bit;
            value = (value << 1) | bit;
        }

        return value;
    }

    /// <summary>Reads a number, most significant bit first, whose bits' probabilities form a tree.</summary>
    /// <param name="probabilities">The tree, its root at index 1; its length is 2 to the number of bits.</param>
    internal int ReadTree(Span<ushort> probabilities)
    {
        int node = 1;
        while (node < probabilities.Length)
        {
            node = (node << 1) | ReadBit(ref probabilities[node]);
        }

        return node - probabilities.Length;
    }

    /// <summary>Reads a number, least significant bit first, whose bits' probabilities form a tree.</summary>
    /// <param name="probabilities">The tree, its root at index 1; its length is 2 to the number of bits.</param>
    internal uint ReadReversedTree(Span<ushort> probabilities)
    {
        int node = 1;
        uint value = 0;
        for (int shift = 0; node < probabilities.Length; shift++)
        {
            int bit = ReadBit(ref probabilities[node]);
            node = (node << 1) | bit;
            value |= (uint)bit << shift;
        }

        return value;
    }

    private byte ReadByte()
    {
        bool isPastEnd = input.Position >= inputEnd;
        byte value = input.ReadByte();
        return isPastEnd ? throw CompressedDataErrors.CorruptLzmaData() : value;
    }
}
