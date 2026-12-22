namespace Snip.Csvkit.Arguments.Input.Decompression;

/// <summary>Reads bzip2's bits, most significant first, taking a byte from the input only when its bits are needed.</summary>
/// <param name="input">The compressed file.</param>
internal sealed class Bzip2BitReader(CompressedInput input)
{
    private uint bits;
    private int available;

    /// <summary>Reads <paramref name="count"/> bits as a number.</summary>
    /// <param name="count">How many bits, at most 24.</param>
    internal int ReadBits(int count)
    {
        while (available < count)
        {
            bits = (bits << 8) | input.ReadByte();
            available += 8;
        }

        available -= count;
        return (int)((bits >> available) & ((1u << count) - 1));
    }

    /// <summary>Reads one bit.</summary>
    internal bool ReadBit() => ReadBits(1) == 1;

    /// <summary>Reads a 32-bit number.</summary>
    internal uint ReadUInt32() => ((uint)ReadBits(16) << 16) | (uint)ReadBits(16);

    /// <summary>Reads the bytes of <paramref name="expected"/>; the first that differs is bad data.</summary>
    /// <param name="expected">The bytes that must come next.</param>
    internal void Expect(ReadOnlySpan<byte> expected)
    {
        foreach (byte value in expected)
        {
            if (ReadBits(8) != value)
            {
                throw CompressedDataErrors.InvalidBzip2Data();
            }
        }
    }
}
