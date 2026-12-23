using System.Numerics;
using Snip.Decompression.Bzip2;

namespace Snip.Decompression;

/// <summary>
/// Decodes bzip2 streams: a header with the block size, blocks, and a CRC over the blocks' CRCs. It holds one block, at
/// most 900,000 entries of four bytes, which the streams it decodes one after another share.
/// </summary>
public sealed class Bzip2Decoder
{
    private readonly Bzip2BlockDecoder blocks = new();

    /// <summary>Whether <paramref name="bytes"/> starts as every bzip2 stream does.</summary>
    /// <param name="bytes">The bytes at a stream's start.</param>
    /// <returns><see langword="true"/> for <c>BZh</c> and a digit from 1 to 9.</returns>
    public static bool StartsWithMagic(ReadOnlySpan<byte> bytes) => bytes.StartsWith("BZh"u8) && bytes.Length > 3 && IsBlockSizeDigit(bytes[3]);

    /// <summary>Decodes the stream at <paramref name="input"/>'s position and leaves the position after it.</summary>
    /// <param name="input">The compressed data.</param>
    /// <returns>The decompressed bytes in order, each segment valid until the next is asked for. A block's bytes are given before its CRC is checked.</returns>
    /// <exception cref="CompressedDataException">The data is bad or truncated; every byte decoded before that has been given.</exception>
    public IEnumerable<ReadOnlyMemory<byte>> DecodeStream(CompressedInput input)
    {
        Bzip2BitReader bits = new(input);
        int blockSize = ReadHeader(bits);
        uint combinedCrc = 0;
        while (ReadIsBlock(bits))
        {
            foreach (ReadOnlyMemory<byte> segment in blocks.DecodeBlock(bits, blockSize))
            {
                yield return segment;
            }

            combinedCrc = BitOperations.RotateLeft(combinedCrc, 1) ^ blocks.Crc;
        }

        if (bits.ReadUInt32() != combinedCrc)
        {
            throw CompressedDataException.Corrupt();
        }
    }

    private static int ReadHeader(Bzip2BitReader bits)
    {
        bits.Expect("BZh"u8);
        int digit = bits.ReadBits(8);
        return IsBlockSizeDigit(digit) ? (digit - '0') * 100_000 : throw CompressedDataException.Corrupt();
    }

    /// <summary>Reads the magic number of a block (the digits of pi) or of the stream's end (those of its square root).</summary>
    private static bool ReadIsBlock(Bzip2BitReader bits)
    {
        bool isEnd = bits.ReadBits(8) switch
        {
            0x31 => false,
            0x17 => true,
            _ => throw CompressedDataException.Corrupt(),
        };
        bits.Expect(isEnd ? [0x72, 0x45, 0x38, 0x50, 0x90] : [0x41, 0x59, 0x26, 0x53, 0x59]);
        return !isEnd;
    }

    private static bool IsBlockSizeDigit(int value) => value is >= '1' and <= '9';
}
