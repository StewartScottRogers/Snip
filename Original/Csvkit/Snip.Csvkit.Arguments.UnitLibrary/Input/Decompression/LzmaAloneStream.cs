using System.Numerics;

namespace Snip.Csvkit.Arguments.Input.Decompression;

/// <summary>
/// Decodes a stream in the older <c>.lzma</c> format, which Python's <c>lzma.open</c> also reads
/// (liblzma 5.8.4's <c>alone_decoder.c</c>, <c>picky</c> as its automatic format detection sets it).
/// </summary>
internal static class LzmaAloneStream
{
    private const ulong UnknownSize = ulong.MaxValue;
    private const ulong SmallestRefusedSize = 1UL << 38;

    /// <summary>Decodes the stream at the input's position.</summary>
    /// <param name="input">The compressed file.</param>
    /// <param name="output">Receives the decompressed bytes.</param>
    internal static void Decode(CompressedInput input, DecompressedOutput output)
    {
        LzmaDecoder lzma = new(output);
        ThrowUnless(lzma.TrySetProperties(input.ReadByte()));
        uint windowSize = (uint)ReadLittleEndian(input, 4);
        ThrowUnless(IsUsualWindowSize(windowSize));
        ulong size = ReadLittleEndian(input, 8);
        ThrowUnless(size is UnknownSize or < SmallestRefusedSize);

        lzma.StartWindow(Math.Max(windowSize, 4096));
        LzmaRangeDecoder bits = new(input);
        bits.Start(long.MaxValue);
        lzma.Decode(bits, size == UnknownSize ? LzmaDecoder.UnknownSize : (long)size, mayHaveEndMarker: true);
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
            throw CompressedDataErrors.UnsupportedLzmaFormat();
        }
    }
}
