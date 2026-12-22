using System.Numerics;

namespace Snip.Csvkit.Arguments.Input.Decompression;

/// <summary>Decodes bzip2 streams: a header with the block size, blocks, and a CRC over the blocks' CRCs.</summary>
internal sealed class Bzip2StreamDecoder : ICompressedStreamDecoder
{
    private readonly Bzip2BlockDecoder blocks = new();

    /// <inheritdoc/>
    public string DataErrorTypeName => CompressedDataErrors.Bzip2TypeName;

    /// <inheritdoc/>
    public bool StartsWithMagic(ReadOnlySpan<byte> bytes) => bytes.StartsWith("BZh"u8) && bytes.Length > 3 && IsBlockSizeDigit(bytes[3]);

    /// <inheritdoc/>
    public void DecodeStream(CompressedInput input, DecompressedOutput output)
    {
        Bzip2BitReader bits = new(input);
        int blockSize = ReadHeader(bits);
        uint combinedCrc = 0;
        while (ReadIsBlock(bits))
        {
            combinedCrc = BitOperations.RotateLeft(combinedCrc, 1) ^ blocks.DecodeBlock(bits, blockSize, output);
        }

        if (bits.ReadUInt32() != combinedCrc)
        {
            throw CompressedDataErrors.InvalidBzip2Data();
        }
    }

    private static int ReadHeader(Bzip2BitReader bits)
    {
        bits.Expect("BZh"u8);
        int digit = bits.ReadBits(8);
        return IsBlockSizeDigit(digit) ? (digit - '0') * 100_000 : throw CompressedDataErrors.InvalidBzip2Data();
    }

    /// <summary>Reads the magic number of a block (the digits of pi) or of the stream's end (those of its square root).</summary>
    private static bool ReadIsBlock(Bzip2BitReader bits)
    {
        bool isEnd = bits.ReadBits(8) switch
        {
            0x31 => false,
            0x17 => true,
            _ => throw CompressedDataErrors.InvalidBzip2Data(),
        };
        bits.Expect(isEnd ? [0x72, 0x45, 0x38, 0x50, 0x90] : [0x41, 0x59, 0x26, 0x53, 0x59]);
        return !isEnd;
    }

    private static bool IsBlockSizeDigit(int value) => value is >= '1' and <= '9';
}
