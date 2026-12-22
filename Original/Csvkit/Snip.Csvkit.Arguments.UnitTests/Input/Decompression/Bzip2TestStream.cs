using Snip.Csvkit.Arguments.Input.Decompression;

namespace Snip.Csvkit.Arguments.UnitTests.Input.Decompression;

/// <summary>
/// Writes a bzip2 stream of one block in which any field can be made wrong. As created it holds <c>a</c>: the
/// symbols 0 (one more of the first byte value) and 2 (the block's end), each coded in two bits.
/// </summary>
internal sealed class Bzip2TestStream
{
    private readonly List<bool> bits = [];

    internal int Origin { get; init; }

    internal bool UsesNoBytes { get; init; }

    internal int CodeCount { get; init; } = 2;

    /// <summary>Gets how many places back each group's code is.</summary>
    internal int[] SelectorRanks { get; init; } = [0];

    internal int FirstCodeLength { get; init; } = 2;

    /// <summary>Gets the bits after the first code length for each code: 0 ends a symbol, 10 makes the length longer and 11 shorter.</summary>
    internal string CodeLengthBits { get; init; } = "000";

    internal string SymbolBits { get; init; } = "0010";

    internal byte[] Text { get; init; } = "a"u8.ToArray();

    internal byte[] ToBytes()
    {
        bits.Clear();
        uint crc = Bzip2Crc.Compute(Text);
        Append(0x425A6831, 32);
        Append(0x314159265359, 48);
        Append(crc, 32);
        Append(0, 1);
        Append(Origin, 24);
        Append(UsesNoBytes ? 0 : 0x0200, 16);
        Append(0x4000, UsesNoBytes ? 0 : 16);
        Append(CodeCount, 3);
        Append(SelectorRanks.Length, 15);
        foreach (int rank in SelectorRanks)
        {
            Append((1L << (rank + 1)) - 2, rank + 1);
        }

        for (int code = 0; code < CodeCount; code++)
        {
            Append(FirstCodeLength, 5);
            Append(CodeLengthBits);
        }

        Append(SymbolBits);
        Append(0x177245385090, 48);
        Append(crc, 32);
        return [.. bits.Chunk(8).Select(chunk => (byte)chunk.Select((bit, index) => bit ? 0x80 >> index : 0).Sum())];
    }

    private void Append(long value, int count)
    {
        for (int shift = count - 1; shift >= 0; shift--)
        {
            bits.Add(((value >> shift) & 1) == 1);
        }
    }

    private void Append(string digits) => bits.AddRange(digits.Select(digit => digit == '1'));
}
