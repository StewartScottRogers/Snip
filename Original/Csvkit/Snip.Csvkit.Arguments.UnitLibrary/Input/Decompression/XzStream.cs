using System.Buffers.Binary;

namespace Snip.Csvkit.Arguments.Input.Decompression;

/// <summary>
/// Decodes an <c>.xz</c> stream as liblzma 5.8.4's <c>stream_decoder.c</c> does: a header, blocks, an index of the
/// blocks' sizes, and a footer, each checked against the others.
/// </summary>
internal static class XzStream
{
    private const int HeaderSize = 12;
    private const byte IndexIndicator = 0;

    /// <summary>Gets the bytes every stream starts with.</summary>
    internal static ReadOnlySpan<byte> HeaderMagic => [0xFD, (byte)'7', (byte)'z', (byte)'X', (byte)'Z', 0];

    /// <summary>Decodes the stream at the input's position.</summary>
    /// <param name="input">The compressed file.</param>
    /// <param name="output">Receives the decompressed bytes.</param>
    internal static void Decode(CompressedInput input, DecompressedOutput output)
    {
        int checkId = ReadHeader(input.ReadBytes(HeaderSize));
        List<(long UnpaddedSize, long UncompressedSize)> blocks = [];
        int start = input.Position;
        for (int size = input.ReadByte(); size != IndexIndicator; size = input.ReadByte())
        {
            input.ReadBytes(((size + 1) * 4) - 1);
            blocks.Add(DecodeBlock(input, output, start, checkId));
            start = input.Position;
        }

        ReadIndex(input, start, blocks);
        ReadFooter(input.ReadBytes(HeaderSize), checkId, input.Position - HeaderSize - start);
    }

    private static int ReadHeader(ReadOnlySpan<byte> header)
    {
        if (!header.StartsWith(HeaderMagic))
        {
            throw CompressedDataErrors.UnsupportedLzmaFormat();
        }

        ReadOnlySpan<byte> flags = header[6..8];
        ThrowUnlessIntact(HasCrc32(flags, header[8..]));
        return ReadCheckId(flags);
    }

    private static int ReadCheckId(ReadOnlySpan<byte> flags) =>
        flags[0] == 0 && flags[1] < 0x10 ? flags[1] : throw CompressedDataErrors.UnsupportedLzmaOptions();

    /// <summary>Decodes a block whose header, from <paramref name="start"/> on, has been read, and gives the sizes the index must have for it.</summary>
    private static (long UnpaddedSize, long UncompressedSize) DecodeBlock(CompressedInput input, DecompressedOutput output, int start, int checkId)
    {
        XzBlockHeader header = XzBlockHeader.Read(input.ReadSince(start));
        int dataStart = input.Position;
        int outputStart = output.Length;
        new Lzma2Decoder(input, output, header.WindowSize).Decode();
        long compressedSize = input.Position - dataStart;
        long uncompressedSize = output.Length - outputStart;
        ThrowUnlessIntact(compressedSize == (header.CompressedSize ?? compressedSize) && uncompressedSize == (header.UncompressedSize ?? uncompressedSize));

        ReadPadding(input, dataStart);
        int checkSize = XzIntegrityCheck.Size(checkId);
        ThrowUnlessIntact(XzIntegrityCheck.Matches(checkId, output.WrittenSince(outputStart), input.ReadBytes(checkSize)));
        return (dataStart - start + compressedSize + checkSize, uncompressedSize);
    }

    private static void ReadIndex(CompressedInput input, int start, List<(long UnpaddedSize, long UncompressedSize)> blocks)
    {
        ThrowUnlessIntact(XzVariableLengthInteger.Read(input.ReadByte) == blocks.Count);
        foreach ((long unpaddedSize, long uncompressedSize) in blocks)
        {
            ThrowUnlessIntact(XzVariableLengthInteger.Read(input.ReadByte) == unpaddedSize);
            ThrowUnlessIntact(XzVariableLengthInteger.Read(input.ReadByte) == uncompressedSize);
        }

        ReadPadding(input, start);
        ReadOnlySpan<byte> index = input.ReadSince(start);
        ThrowUnlessIntact(HasCrc32(index, input.ReadBytes(4)));
    }

    private static void ReadFooter(ReadOnlySpan<byte> footer, int checkId, int indexSize)
    {
        ThrowUnlessIntact(footer.EndsWith("YZ"u8) && HasCrc32(footer[4..10], footer));
        int footerCheckId = ReadCheckId(footer[8..10]);
        long storedIndexSize = (BinaryPrimitives.ReadUInt32LittleEndian(footer[4..]) + 1L) * 4;
        ThrowUnlessIntact(storedIndexSize == indexSize && footerCheckId == checkId);
    }

    /// <summary>Reads the zero bytes that make what starts at <paramref name="start"/> a multiple of four bytes long.</summary>
    private static void ReadPadding(CompressedInput input, int start)
    {
        while ((input.Position - start) % 4 != 0)
        {
            ThrowUnlessIntact(input.ReadByte() == 0);
        }
    }

    private static bool HasCrc32(ReadOnlySpan<byte> bytes, ReadOnlySpan<byte> stored) =>
        ReflectedCrc.Crc32.Compute(bytes) == BinaryPrimitives.ReadUInt32LittleEndian(stored);

    private static void ThrowUnlessIntact(bool isIntact)
    {
        if (!isIntact)
        {
            throw CompressedDataErrors.CorruptLzmaData();
        }
    }
}
