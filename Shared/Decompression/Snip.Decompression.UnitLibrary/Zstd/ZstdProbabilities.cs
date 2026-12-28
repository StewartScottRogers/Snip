using System.Numerics;

namespace Snip.Decompression.Zstd;

/// <summary>Reads the description of a finite state entropy table: how often each symbol occurs (RFC 8878, 4.1.1).</summary>
internal ref struct ZstdProbabilities
{
    private const int SmallestLog = 5;

    private readonly ReadOnlySpan<byte> data;
    private int position;

    private ZstdProbabilities(ReadOnlySpan<byte> data) => this.data = data;

    /// <summary>Reads a description and builds its table.</summary>
    /// <param name="data">The description and whatever follows it.</param>
    /// <param name="largestSymbol">The largest symbol the table may name.</param>
    /// <param name="largestLog">The largest accuracy log it may have, which bounds the table's size.</param>
    /// <param name="consumed">How many bytes the description takes.</param>
    /// <returns>The table.</returns>
    /// <exception cref="CompressedDataException">The description is damaged.</exception>
    internal static ZstdFseTable ReadTable(ReadOnlySpan<byte> data, int largestSymbol, int largestLog, out int consumed)
    {
        ZstdProbabilities bits = new(data);
        int log = bits.Peek(4) + SmallestLog;
        bits.position = 4;
        if (log > largestLog)
        {
            throw CompressedDataException.Corrupt();
        }

        short[] counts = bits.ReadCounts(1 << log, largestSymbol);
        consumed = (bits.position + 7) / 8;
        return consumed <= data.Length ? ZstdFseTable.Build(counts, log) : throw CompressedDataException.Corrupt();
    }

    private short[] ReadCounts(int remaining, int largestSymbol)
    {
        short[] counts = new short[largestSymbol + 1];
        int symbol = 0;
        while (remaining > 0 && symbol <= largestSymbol)
        {
            int probability = ReadProbability(remaining);
            remaining -= Math.Abs(probability);
            counts[symbol++] = (short)probability;
            if (probability == 0)
            {
                symbol += ReadZeroRun();
            }
        }

        return remaining == 0 && symbol <= counts.Length ? counts : throw CompressedDataException.Corrupt();
    }

    /// <summary>A value from -1, "less than one", to <paramref name="remaining"/>; small values take a bit less.</summary>
    private int ReadProbability(int remaining)
    {
        int width = BitOperations.Log2((uint)(remaining + 1)) + 1;
        int value = Peek(width);
        int lowerMask = (1 << (width - 1)) - 1;
        int threshold = (1 << width) - 1 - (remaining + 1);
        if ((value & lowerMask) < threshold)
        {
            position += width - 1;
            return (value & lowerMask) - 1;
        }

        position += width;
        return (value > lowerMask ? value - threshold : value) - 1;
    }

    /// <summary>How many more symbols after a zero also never occur: two-bit counts, each 3 followed by another.</summary>
    private int ReadZeroRun()
    {
        int total = 0;
        int more;
        do
        {
            more = Peek(2);
            position += 2;
            total += more;
        }
        while (more == 3);

        return total;
    }

    /// <summary>The next bits, lowest first; past the data's end they are zero.</summary>
    private readonly int Peek(int count)
    {
        int value = 0;
        for (int index = 0; index < count; index++)
        {
            int at = position + index;
            if (at >> 3 < data.Length)
            {
                value |= ((data[at >> 3] >> (at & 7)) & 1) << index;
            }
        }

        return value;
    }
}
