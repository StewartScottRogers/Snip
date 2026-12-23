namespace Snip.Miller.Decompression;

/// <summary>
/// The Huffman codes of one deflate alphabet as a table looked up by the next nine bits, with a second table for the codes that are
/// longer, as in Go's <c>compress/flate</c>. An entry holds a code's length in its low four bits and the symbol above them; 0 is no code.
/// </summary>
internal sealed class DeflateCodeTable
{
    private const int LongestCode = 15;
    private const int FirstTableBits = 9;
    private const int FirstTableLength = 1 << FirstTableBits;

    /// <summary>In the length of a first table's entry: the code is longer, and the entry's symbol says which second table has it.</summary>
    private const int IsInSecondTable = FirstTableBits + 1;

    private readonly uint[] first = new uint[FirstTableLength];
    private readonly uint[] second = new uint[FirstTableLength << (LongestCode - FirstTableBits)];
    private int secondTableBits;

    /// <summary>Gets how many bits to read before the first look: as many as the shortest code has.</summary>
    public int BitsToStartWith { get; private set; }

    /// <summary>Gives the length of an entry's code.</summary>
    /// <param name="entry">The entry.</param>
    /// <returns>The length, 0 when there is no code.</returns>
    public static int LengthOf(uint entry) => (int)(entry & 15);

    /// <summary>Gives an entry's symbol.</summary>
    /// <param name="entry">The entry.</param>
    /// <returns>The symbol.</returns>
    public static int SymbolOf(uint entry) => (int)(entry >> 4);

    /// <summary>Makes a table that never changes.</summary>
    /// <param name="lengths">The length of each symbol's code.</param>
    /// <returns>The table.</returns>
    public static DeflateCodeTable Of(ReadOnlySpan<byte> lengths)
    {
        DeflateCodeTable table = new();
        table.TrySet(lengths);
        return table;
    }

    /// <summary>Takes the codes that follow from their lengths.</summary>
    /// <param name="lengths">The length of each symbol's code, at most 15; 0 for a symbol that has none.</param>
    /// <returns>Whether every sequence of bits is a code or starts one. As in Go, no codes at all and a single code of one bit are accepted too.</returns>
    public bool TrySet(ReadOnlySpan<byte> lengths)
    {
        Span<int> counts = stackalloc int[LongestCode + 1];
        int longest = 0;
        foreach (byte length in lengths)
        {
            counts[length]++;
            longest = Math.Max(longest, length);
        }

        counts[0] = 0;
        Array.Clear(this.first);
        this.BitsToStartWith = Math.Max(0, counts.IndexOfAnyExcept(0));
        Span<int> nextCodes = stackalloc int[LongestCode + 1];
        int code = 0;
        for (int length = 1; length <= longest; length++)
        {
            code <<= 1;
            nextCodes[length] = code;
            code += counts[length];
        }

        bool isComplete = code == 1 << longest || (code == 1 && longest == 1);
        if (longest > 0 && isComplete)
        {
            this.LinkSecondTables(longest, nextCodes);
            this.PutCodes(lengths, nextCodes);
        }

        return longest == 0 || isComplete;
    }

    /// <summary>Reads at least so many bits before the first look. Every block ends with its end symbol, so its length is safe, and Go does the same.</summary>
    /// <param name="length">The length of a code that must still come.</param>
    public void StartWithAtLeast(int length) => this.BitsToStartWith = Math.Max(this.BitsToStartWith, length);

    /// <summary>Finds the code that bits start with. The bits not read yet are 0, so an entry longer than what was read asks for more.</summary>
    /// <param name="bits">The next bits, the first one lowest.</param>
    /// <returns>The entry.</returns>
    public uint Find(uint bits)
    {
        uint entry = this.first[bits & (FirstTableLength - 1)];
        return LengthOf(entry) == IsInSecondTable
            ? this.second[(SymbolOf(entry) << this.secondTableBits) | (int)((bits >> FirstTableBits) & ((1u << this.secondTableBits) - 1))]
            : entry;
    }

    private static int Reverse(int code, int length)
    {
        int reversed = 0;
        for (int bit = 0; bit < length; bit++)
        {
            reversed = (reversed << 1) | ((code >> bit) & 1);
        }

        return reversed;
    }

    private void LinkSecondTables(int longest, ReadOnlySpan<int> nextCodes)
    {
        this.secondTableBits = Math.Max(0, longest - FirstTableBits);
        if (this.secondTableBits == 0)
        {
            return;
        }

        int firstLinked = nextCodes[FirstTableBits + 1] >> 1;
        for (int start = firstLinked; start < FirstTableLength; start++)
        {
            this.first[Reverse(start, FirstTableBits)] = (uint)(((start - firstLinked) << 4) | IsInSecondTable);
        }
    }

    private void PutCodes(ReadOnlySpan<byte> lengths, Span<int> nextCodes)
    {
        for (int symbol = 0; symbol < lengths.Length; symbol++)
        {
            int length = lengths[symbol];
            if (length > 0)
            {
                this.PutCode((uint)((symbol << 4) | length), length, Reverse(nextCodes[length], length));
                nextCodes[length]++;
            }
        }
    }

    private void PutCode(uint entry, int length, int reversed)
    {
        if (length <= FirstTableBits)
        {
            PutEverywhere(this.first, entry, reversed, 1 << length);
            return;
        }

        int table = SymbolOf(this.first[reversed & (FirstTableLength - 1)]);
        Span<uint> entries = this.second.AsSpan(table << this.secondTableBits, 1 << this.secondTableBits);
        PutEverywhere(entries, entry, reversed >> FirstTableBits, 1 << (length - FirstTableBits));
    }

    private static void PutEverywhere(Span<uint> entries, uint entry, int from, int step)
    {
        for (int at = from; at < entries.Length; at += step)
        {
            entries[at] = entry;
        }
    }
}
