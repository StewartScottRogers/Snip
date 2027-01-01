namespace Snip.Decompression.Zstd;

/// <summary>
/// One of the three things a sequence is made of: what its codes mean, the table used when a block describes none, and the limits
/// of one it does describe (RFC 8878, 3.1.1.3.2). It keeps the frame's last table for a block that uses it again.
/// </summary>
internal sealed class ZstdSequenceAlphabet
{
    private const int Predefined = 0;
    private const int RunLength = 1;
    private const int Described = 2;

    private readonly int largestCode;
    private readonly int largestLog;
    private readonly ZstdFseTable predefined;

    private ZstdSequenceAlphabet(int largestCode, int largestLog, ReadOnlySpan<short> predefinedCounts, int predefinedLog)
    {
        this.largestCode = largestCode;
        this.largestLog = largestLog;
        predefined = ZstdFseTable.Build(predefinedCounts, predefinedLog);
    }

    /// <summary>Gets the table the block in hand is decoded with.</summary>
    internal ZstdFseTable? Table { get; private set; }

    /// <summary>The alphabet of how many literals come before a match.</summary>
    internal static ZstdSequenceAlphabet LiteralLengths() => new(
        35,
        9,
        [4, 3, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 1, 1, 1, 2, 2, 2, 2, 2, 2, 2, 2, 2, 3, 2, 1, 1, 1, 1, 1, -1, -1, -1, -1],
        6);

    /// <summary>The alphabet of how far back a match starts.</summary>
    internal static ZstdSequenceAlphabet Offsets() => new(
        31,
        8,
        [1, 1, 1, 1, 1, 1, 2, 2, 2, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, -1, -1, -1, -1, -1],
        5);

    /// <summary>The alphabet of how long a match is.</summary>
    internal static ZstdSequenceAlphabet MatchLengths() => new(
        52,
        9,
        [1, 4, 3, 2, 2, 2, 2, 2, 2, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, -1, -1, -1, -1, -1, -1, -1],
        6);

    /// <summary>Takes the block's table: the predefined one, one code repeated, one it describes, or the one used last.</summary>
    /// <param name="mode">The two bits that say which.</param>
    /// <param name="data">What follows: the code or the description, if the mode has one.</param>
    /// <returns>How many bytes of <paramref name="data"/> were read.</returns>
    /// <exception cref="CompressedDataException">The table is damaged, or there is none to use again.</exception>
    internal int ReadTable(int mode, ReadOnlySpan<byte> data)
    {
        if (mode == Described)
        {
            Table = ZstdProbabilities.ReadTable(data, largestCode, largestLog, out int consumed);
            return consumed;
        }

        Table = mode switch
        {
            Predefined => predefined,
            RunLength => RepeatingTheCode(data),
            _ => Table ?? throw CompressedDataException.Corrupt(),
        };
        return mode == RunLength ? 1 : 0;
    }

    private ZstdFseTable RepeatingTheCode(ReadOnlySpan<byte> data) =>
        !data.IsEmpty && data[0] <= largestCode ? ZstdFseTable.Repeating(data[0]) : throw CompressedDataException.Corrupt();
}
