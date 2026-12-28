namespace Snip.Decompression.Zstd;

/// <summary>
/// Reads a compressed block's sequences section and writes the block: before each match some literals, then the literals left over
/// (RFC 8878, 3.1.1.3.2 and 3.1.1.4). It keeps the frame's tables and last three offsets from block to block.
/// </summary>
internal sealed class ZstdSequences
{
    private const int TwoByteCount = 128;
    private const int ThreeByteCount = 255;
    private const int LongCountBase = 0x7F00;

    private readonly ZstdSequenceAlphabet literalLengths = ZstdSequenceAlphabet.LiteralLengths();
    private readonly ZstdSequenceAlphabet offsets = ZstdSequenceAlphabet.Offsets();
    private readonly ZstdSequenceAlphabet matchLengths = ZstdSequenceAlphabet.MatchLengths();
    private readonly ZstdRepeatOffsets recent = new();

    private static ReadOnlySpan<int> LiteralLengthBases =>
        [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 18, 20, 22, 24, 28, 32, 40, 48, 64, 128, 256, 512, 1024, 2048, 4096, 8192, 16384, 32768, 65536];

    private static ReadOnlySpan<byte> LiteralLengthBits =>
        [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 3, 3, 4, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16];

    private static ReadOnlySpan<int> MatchLengthBases =>
    [
        3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34,
        35, 37, 39, 41, 43, 47, 51, 59, 67, 83, 99, 131, 259, 515, 1027, 2051, 4099, 8195, 16387, 32771, 65539,
    ];

    private static ReadOnlySpan<byte> MatchLengthBits =>
    [
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        1, 1, 1, 1, 2, 2, 3, 3, 4, 4, 5, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16,
    ];

    /// <summary>Writes the block to the window.</summary>
    /// <param name="section">The block after its literals section.</param>
    /// <param name="literals">The block's literals.</param>
    /// <param name="window">Receives the block.</param>
    /// <param name="largest">The most bytes the block may give.</param>
    /// <exception cref="CompressedDataException">The section is damaged, or a match starts before the window.</exception>
    internal void Execute(ReadOnlyMemory<byte> section, ReadOnlySpan<byte> literals, SlidingWindow window, int largest)
    {
        int count = ReadCount(section.Span, out int consumed);
        int used = count == 0 ? 0 : Run(section[consumed..], count, literals, window, largest);
        if (count == 0 && consumed != section.Length)
        {
            throw CompressedDataException.Corrupt();
        }

        window.Write(literals[used..]);
    }

    private static int ReadCount(ReadOnlySpan<byte> section, out int consumed)
    {
        ThrowIfShorter(section, 1);
        int first = section[0];
        consumed = first switch
        {
            < TwoByteCount => 1,
            < ThreeByteCount => 2,
            _ => 3,
        };
        ThrowIfShorter(section, consumed);
        return consumed switch
        {
            1 => first,
            2 => ((first - TwoByteCount) << 8) + section[1],
            _ => section[1] + (section[2] << 8) + LongCountBase,
        };
    }

    private static void ThrowIfShorter(ReadOnlySpan<byte> data, int length)
    {
        if (data.Length < length)
        {
            throw CompressedDataException.Corrupt();
        }
    }

    /// <summary>Reads the byte that says how each table is given, then the tables.</summary>
    /// <returns>Where the sequences' stream starts.</returns>
    private int ReadTables(ReadOnlySpan<byte> data)
    {
        ThrowIfShorter(data, 1);
        int modes = data[0];
        if ((modes & 3) != 0)
        {
            throw CompressedDataException.Corrupt();
        }

        int position = 1;
        position += literalLengths.ReadTable(modes >> 6, data[position..]);
        position += offsets.ReadTable((modes >> 4) & 3, data[position..]);
        return position + matchLengths.ReadTable((modes >> 2) & 3, data[position..]);
    }

    /// <returns>How many literals the sequences used.</returns>
    private int Run(ReadOnlyMemory<byte> section, int count, ReadOnlySpan<byte> literals, SlidingWindow window, int largest)
    {
        int start = ReadTables(section.Span);
        ZstdBackwardBits bits = ZstdBackwardBits.Open(section[start..]);
        States states = new(bits.Read(literalLengths.Table!.Log), bits.Read(offsets.Table!.Log), bits.Read(matchLengths.Table!.Log));
        int used = 0;
        int written = 0;
        for (int index = 0; index < count; index++)
        {
            Sequence sequence = Decode(states, ref bits);
            written += sequence.Literals + sequence.Length;
            if (sequence.Literals > literals.Length - used || written > largest - (literals.Length - used - sequence.Literals) || bits.Remaining < 0)
            {
                throw CompressedDataException.Corrupt();
            }

            window.Write(literals.Slice(used, sequence.Literals));
            used += sequence.Literals;
            window.CopyFromBack(sequence.Offset - 1, sequence.Length);
            states = index == count - 1 ? states : Advance(states, ref bits);
        }

        bits.ThrowUnlessConsumed();
        return used;
    }

    private Sequence Decode(States states, ref ZstdBackwardBits bits)
    {
        int offsetCode = offsets.Table!.SymbolOf(states.Offset);
        int matchCode = matchLengths.Table!.SymbolOf(states.Match);
        int literalCode = literalLengths.Table!.SymbolOf(states.Literal);
        uint offsetValue = (1u << offsetCode) + (uint)bits.Read(offsetCode);
        int length = MatchLengthBases[matchCode] + bits.Read(MatchLengthBits[matchCode]);
        int literals = LiteralLengthBases[literalCode] + bits.Read(LiteralLengthBits[literalCode]);
        return new(literals, recent.Resolve(offsetValue, literals == 0), length);
    }

    private States Advance(States states, ref ZstdBackwardBits bits)
    {
        int literal = literalLengths.Table!.Next(states.Literal, ref bits);
        int match = matchLengths.Table!.Next(states.Match, ref bits);
        return new(literal, offsets.Table!.Next(states.Offset, ref bits), match);
    }

    private readonly record struct States(int Literal, int Offset, int Match);

    private readonly record struct Sequence(int Literals, uint Offset, int Length);
}
