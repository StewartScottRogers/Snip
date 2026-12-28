using System.Numerics;

namespace Snip.Decompression.Zstd;

/// <summary>A finite state entropy decoding table (RFC 8878, 4.1): for each state its symbol and how the next state is read.</summary>
internal sealed class ZstdFseTable
{
    private readonly Entry[] entries;

    private ZstdFseTable(Entry[] entries, int log)
    {
        this.entries = entries;
        Log = log;
    }

    /// <summary>Gets how many bits the first state takes.</summary>
    internal int Log { get; }

    /// <summary>The table that gives one symbol for ever and reads no bits.</summary>
    /// <param name="symbol">The symbol.</param>
    internal static ZstdFseTable Repeating(byte symbol) => new([new Entry(symbol, 0, 0)], 0);

    /// <summary>Builds a table from how often each symbol occurs.</summary>
    /// <param name="counts">
    /// Per symbol, its share of the states, or -1 for one state at the table's end. The shares, with 1 for each -1, must add up to
    /// the table's size.
    /// </param>
    /// <param name="log">The table's size as a power of two, from 5.</param>
    /// <returns>The table.</returns>
    internal static ZstdFseTable Build(ReadOnlySpan<short> counts, int log)
    {
        int size = 1 << log;
        byte[] symbols = new byte[size];
        int[] occurrences = new int[counts.Length];
        int end = size;
        for (int symbol = 0; symbol < counts.Length; symbol++)
        {
            occurrences[symbol] = Math.Abs(counts[symbol]);
            if (counts[symbol] < 0)
            {
                symbols[--end] = (byte)symbol;
            }
        }

        Spread(counts, symbols, end);
        Entry[] entries = new Entry[size];
        for (int state = 0; state < size; state++)
        {
            byte symbol = symbols[state];
            int occurrence = occurrences[symbol]++;
            int width = log - BitOperations.Log2((uint)occurrence);
            entries[state] = new(symbol, (byte)width, (ushort)((occurrence << width) - size));
        }

        return new(entries, log);
    }

    /// <summary>The symbol of a state.</summary>
    /// <param name="state">The state.</param>
    internal byte SymbolOf(int state) => entries[state].Symbol;

    /// <summary>Gives the state after <paramref name="state"/>, reading the bits that choose it.</summary>
    /// <param name="state">The state.</param>
    /// <param name="bits">The stream.</param>
    internal int Next(int state, ref ZstdBackwardBits bits)
    {
        Entry entry = entries[state];
        return entry.Baseline + bits.Read(entry.Width);
    }

    /// <summary>Puts each symbol that occurs one or more times in the states below <paramref name="end"/>, a fixed step apart.</summary>
    private static void Spread(ReadOnlySpan<short> counts, byte[] symbols, int end)
    {
        int step = (symbols.Length >> 1) + (symbols.Length >> 3) + 3;
        int mask = symbols.Length - 1;
        int position = 0;
        for (int symbol = 0; symbol < counts.Length; symbol++)
        {
            for (int index = 0; index < counts[symbol]; index++)
            {
                symbols[position] = (byte)symbol;
                do
                {
                    position = (position + step) & mask;
                }
                while (position >= end);
            }
        }
    }

    private readonly record struct Entry(byte Symbol, byte Width, ushort Baseline);
}
