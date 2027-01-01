using System.Numerics;

namespace Snip.Decompression.Zstd;

/// <summary>
/// Bits read from the end of a stream towards its start (RFC 8878, 4.1.1): the last byte's highest set bit marks the end.
/// Bits read past the start are zero, and <see cref="Remaining"/> then falls below zero.
/// </summary>
internal struct ZstdBackwardBits
{
    private readonly ReadOnlyMemory<byte> data;

    private ZstdBackwardBits(ReadOnlyMemory<byte> data, int remaining)
    {
        this.data = data;
        Remaining = remaining;
    }

    /// <summary>Gets how many bits are left.</summary>
    internal int Remaining { get; private set; }

    /// <summary>Opens a stream.</summary>
    /// <param name="data">The whole stream.</param>
    /// <returns>The reader, before the first bit after the end mark.</returns>
    /// <exception cref="CompressedDataException">The stream is empty or has no end mark.</exception>
    internal static ZstdBackwardBits Open(ReadOnlyMemory<byte> data)
    {
        if (data.IsEmpty || data.Span[^1] == 0)
        {
            throw CompressedDataException.Corrupt();
        }

        return new(data, ((data.Length - 1) * 8) + BitOperations.Log2(data.Span[^1]));
    }

    /// <summary>The next bits, without reading them.</summary>
    /// <param name="count">How many, at most 31.</param>
    internal readonly int Peek(int count)
    {
        int start = Remaining - count;
        int missing = Math.Max(0, -start);
        if (missing >= count)
        {
            return 0;
        }

        start = Math.Max(0, start);
        ReadOnlySpan<byte> bytes = data.Span[(start >> 3)..];
        ulong bits = 0;
        for (int index = Math.Min(bytes.Length, 5) - 1; index >= 0; index--)
        {
            bits = (bits << 8) | bytes[index];
        }

        return (int)((bits >> (start & 7)) & ((1UL << (count - missing)) - 1)) << missing;
    }

    /// <summary>Passes over bits.</summary>
    /// <param name="count">How many.</param>
    internal void Skip(int count) => Remaining -= count;

    /// <summary>Reads bits.</summary>
    /// <param name="count">How many, at most 31.</param>
    internal int Read(int count)
    {
        int value = Peek(count);
        Skip(count);
        return value;
    }

    /// <summary>Throws unless every bit, and no more, has been read.</summary>
    internal readonly void ThrowUnlessConsumed()
    {
        if (Remaining != 0)
        {
            throw CompressedDataException.Corrupt();
        }
    }
}
