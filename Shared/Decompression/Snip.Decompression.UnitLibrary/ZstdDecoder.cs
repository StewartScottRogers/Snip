using System.Buffers.Binary;
using Snip.Decompression.Zstd;

namespace Snip.Decompression;

/// <summary>
/// Decodes Zstandard frames (RFC 8878) without dictionaries. It holds one block of at most 128 KiB, its tables and a window
/// that grows with what is written, up to the size the frame declares and at most <see cref="MaximumWindowSize"/>.
/// </summary>
public static class ZstdDecoder
{
    /// <summary>The largest window a frame may declare, 512 MiB, which is mlr's limit.</summary>
    public const int MaximumWindowSize = 1 << 29;

    private const uint FrameMagic = 0xFD2FB528;
    private const uint SkippableMagic = 0x184D2A50;
    private const uint SkippableMagicMask = 0xFFFFFFF0;
    private const int SkippedAtOnce = 64 * 1024;

    /// <summary>
    /// Decodes the frame at <paramref name="input"/>'s position and leaves the position after it. A skippable frame is passed
    /// over and gives nothing.
    /// </summary>
    /// <param name="input">The compressed data.</param>
    /// <returns>
    /// The decompressed bytes in order, each segment valid until the next is asked for. A block is given once all of it is
    /// decoded, the last block once the checksum's bytes are read, and before the checksum is compared.
    /// </returns>
    /// <exception cref="CompressedDataException">The data is bad or truncated; every block decoded before that has been given.</exception>
    public static IEnumerable<ReadOnlyMemory<byte>> DecodeStream(CompressedInput input)
    {
        uint magic = BinaryPrimitives.ReadUInt32LittleEndian(input.ReadBytes(4));
        if ((magic & SkippableMagicMask) == SkippableMagic)
        {
            Skip(input, BinaryPrimitives.ReadUInt32LittleEndian(input.ReadBytes(4)));
            yield break;
        }

        if (magic != FrameMagic)
        {
            throw CompressedDataException.UnsupportedFormat();
        }

        foreach (ReadOnlyMemory<byte> segment in DecodeFrame(input))
        {
            yield return segment;
        }
    }

    private static IEnumerable<ReadOnlyMemory<byte>> DecodeFrame(CompressedInput input)
    {
        ZstdFrame frame = new(ZstdFrameHeader.Read(input));
        while (!frame.HasEnded)
        {
            frame.DecodeBlock(input);
            foreach (ReadOnlyMemory<byte> segment in frame.TakeNew())
            {
                yield return segment;
            }

            frame.ThrowIfContentIsTooLong();
        }

        frame.Verify();
    }

    private static void Skip(CompressedInput input, uint count)
    {
        for (long left = count; left > 0; left -= SkippedAtOnce)
        {
            input.ReadBytes((int)Math.Min(left, SkippedAtOnce));
        }
    }
}
