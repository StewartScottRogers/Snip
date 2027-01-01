using System.Numerics;

namespace Snip.Decompression.Zstd;

/// <summary>A Huffman decoding table for literals, built from the weights a block describes it by (RFC 8878, 4.2.1).</summary>
internal sealed class ZstdHuffmanTable
{
    private const int LongestCode = 11;
    private const int MostWeights = 255;
    private const int DirectHeader = 128;
    private const int LargestWeightLog = 6;

    private readonly byte[] symbols;
    private readonly byte[] widths;
    private readonly int longest;

    private ZstdHuffmanTable(ReadOnlySpan<byte> weights, int longest)
    {
        this.longest = longest;
        symbols = new byte[1 << longest];
        widths = new byte[1 << longest];
        Fill(weights);
    }

    /// <summary>Reads a table's description.</summary>
    /// <param name="data">The description and whatever follows it.</param>
    /// <param name="consumed">How many bytes the description takes.</param>
    /// <returns>The table.</returns>
    /// <exception cref="CompressedDataException">The description is damaged.</exception>
    internal static ZstdHuffmanTable Read(ReadOnlyMemory<byte> data, out int consumed)
    {
        ThrowIfShorter(data, 1);
        int header = data.Span[0];
        Span<byte> weights = stackalloc byte[MostWeights + 1];
        int count;
        if (header < DirectHeader)
        {
            consumed = 1 + header;
            ThrowIfShorter(data, consumed);
            count = DecodeWeights(data.Slice(1, header), weights);
        }
        else
        {
            count = header - DirectHeader + 1;
            consumed = 1 + ((count + 1) / 2);
            ThrowIfShorter(data, consumed);
            Unpack(data.Span[1..], weights[..count]);
        }

        int longest = Complete(weights, ref count);
        return new(weights[..count], longest);
    }

    /// <summary>Decodes one stream of literals, which must give just enough of them.</summary>
    /// <param name="stream">The whole stream.</param>
    /// <param name="literals">Receives the literals.</param>
    /// <exception cref="CompressedDataException">The stream is damaged.</exception>
    internal void Decode(ReadOnlyMemory<byte> stream, Span<byte> literals)
    {
        ZstdBackwardBits bits = ZstdBackwardBits.Open(stream);
        for (int index = 0; index < literals.Length; index++)
        {
            int code = bits.Peek(longest);
            literals[index] = symbols[code];
            bits.Skip(widths[code]);
        }

        bits.ThrowUnlessConsumed();
    }

    private static void ThrowIfShorter(ReadOnlyMemory<byte> data, int length)
    {
        if (data.Length < length)
        {
            throw CompressedDataException.Corrupt();
        }
    }

    /// <summary>Two weights to a byte, the first in the high half.</summary>
    private static void Unpack(ReadOnlySpan<byte> packed, Span<byte> weights)
    {
        for (int index = 0; index < weights.Length; index++)
        {
            weights[index] = (byte)((index & 1) == 0 ? packed[index / 2] >> 4 : packed[index / 2] & 15);
        }
    }

    /// <summary>Decodes finite state entropy compressed weights: two states take turns until the stream runs out.</summary>
    private static int DecodeWeights(ReadOnlyMemory<byte> data, Span<byte> weights)
    {
        ZstdFseTable table = ZstdProbabilities.ReadTable(data.Span, byte.MaxValue, LargestWeightLog, out int consumed);
        ZstdBackwardBits bits = ZstdBackwardBits.Open(data[consumed..]);
        int current = bits.Read(table.Log);
        int other = bits.Read(table.Log);
        int count = 0;
        while (count < MostWeights - 1)
        {
            weights[count++] = table.SymbolOf(current);
            current = table.Next(current, ref bits);
            if (bits.Remaining < 0)
            {
                weights[count++] = table.SymbolOf(other);
                return count;
            }

            (current, other) = (other, current);
        }

        throw CompressedDataException.Corrupt();
    }

    /// <summary>Adds the last symbol's weight, which is not written, and gives the longest code's length.</summary>
    private static int Complete(Span<byte> weights, ref int count)
    {
        int total = 0;
        foreach (byte weight in weights[..count])
        {
            total += weight <= LongestCode ? (1 << weight) >> 1 : throw CompressedDataException.Corrupt();
        }

        int longest = BitOperations.Log2((uint)total) + 1;
        int left = (1 << longest) - total;
        if (total == 0 || longest > LongestCode || !BitOperations.IsPow2(left))
        {
            throw CompressedDataException.Corrupt();
        }

        weights[count++] = (byte)(BitOperations.Log2((uint)left) + 1);
        return longest;
    }

    /// <summary>Codes go from the longest to the shortest, and within one length in the symbols' order.</summary>
    private void Fill(ReadOnlySpan<byte> weights)
    {
        int position = 0;
        for (int weight = 1; weight <= longest; weight++)
        {
            int length = 1 << (weight - 1);
            for (int symbol = 0; symbol < weights.Length; symbol++)
            {
                if (weights[symbol] == weight)
                {
                    symbols.AsSpan(position, length).Fill((byte)symbol);
                    widths.AsSpan(position, length).Fill((byte)(longest + 1 - weight));
                    position += length;
                }
            }
        }
    }
}
