using System.Numerics;
using Snip.Decompression.Lzma;

namespace Snip.Decompression;

/// <summary>
/// Decodes streams in the older <c>.lzma</c> format (liblzma 5.8.4's <c>alone_decoder.c</c>, <c>picky</c> as its
/// automatic format detection sets it).
/// </summary>
public static class LzmaAloneDecoder
{
    private const ulong UnknownSize = ulong.MaxValue;
    private const ulong SmallestRefusedSize = 1UL << 38;
    private const uint SmallestWindowSize = 4096;

    /// <summary>Decodes the stream at <paramref name="input"/>'s position and leaves the position after it.</summary>
    /// <param name="input">The compressed data.</param>
    /// <returns>The decompressed bytes in order, each segment valid until the next is asked for.</returns>
    /// <exception cref="CompressedDataException">The data is bad or truncated; every byte decoded before that has been given.</exception>
    public static IEnumerable<ReadOnlyMemory<byte>> DecodeStream(CompressedInput input)
    {
        byte properties = input.ReadByte();
        ThrowUnless(LzmaDecoder.AreSupported(properties));
        uint windowSize = (uint)ReadLittleEndian(input, 4);
        ThrowUnless(IsUsualWindowSize(windowSize));
        ulong size = ReadLittleEndian(input, 8);
        ThrowUnless(size is UnknownSize or < SmallestRefusedSize);

        LzmaDecoder lzma = new(new SlidingWindow(Math.Max(windowSize, SmallestWindowSize)));
        lzma.SetProperties(properties);
        LzmaRangeDecoder bits = new(input);
        bits.Start(long.MaxValue);
        foreach (ReadOnlyMemory<byte> segment in lzma.Decode(bits, size == UnknownSize ? LzmaDecoder.UnknownSize : (long)size, mayHaveEndMarker: true))
        {
            yield return segment;
        }
    }

    /// <summary>liblzma takes other data for <c>.lzma</c> less often by refusing window sizes that are not 2^n, 2^n + 2^(n-1), 0 or the largest.</summary>
    private static bool IsUsualWindowSize(uint size)
    {
        uint withoutLowestBit = size & (size - 1);
        return size == uint.MaxValue || withoutLowestBit == 0 || (BitOperations.IsPow2(withoutLowestBit) && withoutLowestBit >> 1 == (size ^ withoutLowestBit));
    }

    private static ulong ReadLittleEndian(CompressedInput input, int count)
    {
        ulong value = 0;
        for (int index = 0; index < count; index++)
        {
            value |= (ulong)input.ReadByte() << (8 * index);
        }

        return value;
    }

    private static void ThrowUnless(bool isSupported)
    {
        if (!isSupported)
        {
            throw CompressedDataException.UnsupportedFormat();
        }
    }
}
