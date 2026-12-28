namespace Snip.Decompression.Zstd;

/// <summary>What a frame's header declares (RFC 8878, 3.1.1.1).</summary>
/// <param name="WindowSize">The most bytes back a match may copy from.</param>
/// <param name="ContentSize">How many bytes the frame holds, when it says.</param>
/// <param name="HasChecksum">Whether a checksum follows the last block.</param>
internal readonly record struct ZstdFrameHeader(uint WindowSize, ulong? ContentSize, bool HasChecksum)
{
    private const int ReservedBit = 0x08;
    private const int SingleSegmentBit = 0x20;
    private const int ChecksumBit = 0x04;
    private const ulong SmallestSegmentWindow = 1024;

    /// <summary>Reads the header that follows a frame's magic number.</summary>
    /// <param name="input">The compressed data.</param>
    /// <returns>The header.</returns>
    /// <exception cref="CompressedDataException">
    /// The data ends, sets the reserved bit, declares a window over <see cref="ZstdDecoder.MaximumWindowSize"/> or names a dictionary.
    /// </exception>
    internal static ZstdFrameHeader Read(CompressedInput input)
    {
        int descriptor = input.ReadByte();
        if ((descriptor & ReservedBit) != 0)
        {
            throw CompressedDataException.UnsupportedOptions();
        }

        bool isSingleSegment = (descriptor & SingleSegmentBit) != 0;
        ulong windowSize = isSingleSegment ? 0 : WindowSizeOf(input.ReadByte());
        ulong dictionary = ReadDictionary(input, descriptor & 3);
        ulong? contentSize = ReadContentSize(input, descriptor >> 6, isSingleSegment);
        windowSize = isSingleSegment ? Math.Max(contentSize.GetValueOrDefault(), SmallestSegmentWindow) : windowSize;
        ThrowIfUnsupported(windowSize, dictionary);
        return new((uint)windowSize, contentSize, (descriptor & ChecksumBit) != 0);
    }

    private static void ThrowIfUnsupported(ulong windowSize, ulong dictionary)
    {
        if (windowSize > ZstdDecoder.MaximumWindowSize)
        {
            throw CompressedDataException.WindowTooLarge(ZstdDecoder.MaximumWindowSize);
        }

        if (dictionary != 0)
        {
            throw CompressedDataException.UnknownDictionary();
        }
    }

    /// <summary>The dictionary's ID, of 0, 1, 2 or 4 bytes.</summary>
    private static ulong ReadDictionary(CompressedInput input, int flag) => ReadLittleEndian(input, flag == 3 ? 4 : flag);

    /// <summary>A power of two from 1 KiB, plus up to seven eighths of it.</summary>
    private static ulong WindowSizeOf(byte windowDescriptor)
    {
        ulong size = 1UL << (10 + (windowDescriptor >> 3));
        return size + (size / 8 * (ulong)(windowDescriptor & 7));
    }

    private static ulong? ReadContentSize(CompressedInput input, int flag, bool isSingleSegment) => flag switch
    {
        0 => isSingleSegment ? input.ReadByte() : null,
        1 => ReadLittleEndian(input, 2) + 256,
        2 => ReadLittleEndian(input, 4),
        _ => ReadLittleEndian(input, 8),
    };

    private static ulong ReadLittleEndian(CompressedInput input, int count)
    {
        ulong value = 0;
        for (int index = 0; index < count; index++)
        {
            value |= (ulong)input.ReadByte() << (8 * index);
        }

        return value;
    }
}
