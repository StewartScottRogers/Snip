using System.Buffers.Binary;
using Snip.Decompression.Lzma;
using Snip.Decompression.Xz;

namespace Snip.Decompression;

/// <summary>
/// Decodes <c>.xz</c> streams as liblzma 5.8.4's <c>stream_decoder.c</c> does: a header, blocks, an index of the
/// blocks' sizes, and a footer, each checked against the others.
/// </summary>
/// <param name="maximumWindowSize">The largest window, in bytes, that a block's header may ask for. A block that asks for
/// more is refused with <see cref="CompressedDataError.WindowTooLarge"/> before any memory is taken for it. Whatever this
/// allows, a window takes only as much memory as was decompressed into it, and at most 1 GiB.</param>
public sealed class XzDecoder(uint maximumWindowSize = uint.MaxValue)
{
    private const int HeaderSize = 12;
    private const byte IndexIndicator = 0;

    /// <summary>Gets the bytes that every stream starts with.</summary>
    public static ReadOnlySpan<byte> HeaderMagic => [0xFD, (byte)'7', (byte)'z', (byte)'X', (byte)'Z', 0];

    /// <summary>Decodes the stream at <paramref name="input"/>'s position and leaves the position after it.</summary>
    /// <param name="input">The compressed data.</param>
    /// <returns>The decompressed bytes in order, each segment valid until the next is asked for. A block's bytes are given before its integrity check.</returns>
    /// <exception cref="CompressedDataException">The data is bad, truncated or not decoded yet; every byte decoded before that has been given.</exception>
    public IEnumerable<ReadOnlyMemory<byte>> DecodeStream(CompressedInput input)
    {
        int checkId = ReadHeader(input.ReadBytes(HeaderSize));
        using XzBlockSizes blocks = new();
        for (byte size = input.ReadByte(); size != IndexIndicator; size = input.ReadByte())
        {
            byte[] header = [size, .. input.ReadBytes(((size + 1) * 4) - 1)];
            foreach (ReadOnlyMemory<byte> segment in DecodeBlock(input, header, checkId, blocks))
            {
                yield return segment;
            }
        }

        long indexSize = new XzIndexReader(input).ReadAndVerify(blocks);
        ReadFooter(input.ReadBytes(HeaderSize), checkId, indexSize);
    }

    private static int ReadHeader(ReadOnlySpan<byte> header)
    {
        if (!header.StartsWith(HeaderMagic))
        {
            throw CompressedDataException.UnsupportedFormat();
        }

        ReadOnlySpan<byte> flags = header[6..8];
        ThrowUnlessIntact(HasCrc32(flags, header[8..]));
        return ReadCheckId(flags);
    }

    private static int ReadCheckId(ReadOnlySpan<byte> flags) =>
        flags[0] == 0 && flags[1] < 0x10 ? flags[1] : throw CompressedDataException.UnsupportedOptions();

    /// <summary>Decodes the block that follows its <paramref name="headerBytes"/> and adds to <paramref name="blocks"/> the sizes the index must have for it.</summary>
    private IEnumerable<ReadOnlyMemory<byte>> DecodeBlock(CompressedInput input, byte[] headerBytes, int checkId, XzBlockSizes blocks)
    {
        XzBlockHeader header = XzBlockHeader.Read(headerBytes);
        if (header.WindowSize > maximumWindowSize)
        {
            throw CompressedDataException.WindowTooLarge(maximumWindowSize);
        }

        using XzIntegrityCheck check = new(checkId);
        long dataStart = input.Position;
        long uncompressedSize = 0;
        foreach (ReadOnlyMemory<byte> segment in new Lzma2Decoder(input, new SlidingWindow(header.WindowSize)).Decode())
        {
            check.Append(segment.Span);
            uncompressedSize += segment.Length;
            yield return segment;
        }

        long compressedSize = input.Position - dataStart;
        ThrowUnlessIntact(compressedSize == (header.CompressedSize ?? compressedSize) && uncompressedSize == (header.UncompressedSize ?? uncompressedSize));

        ReadPadding(input, compressedSize);
        ThrowUnlessIntact(check.Matches(input.ReadBytes(check.Size)));
        blocks.Add(headerBytes.Length + compressedSize + check.Size, uncompressedSize);
    }

    private static void ReadFooter(ReadOnlySpan<byte> footer, int checkId, long indexSize)
    {
        ThrowUnlessIntact(footer.EndsWith("YZ"u8) && HasCrc32(footer[4..10], footer));
        int footerCheckId = ReadCheckId(footer[8..10]);
        long storedIndexSize = (BinaryPrimitives.ReadUInt32LittleEndian(footer[4..]) + 1L) * 4;
        ThrowUnlessIntact(storedIndexSize == indexSize && footerCheckId == checkId);
    }

    /// <summary>Reads the zero bytes that make data of <paramref name="size"/> bytes a multiple of four bytes long.</summary>
    private static void ReadPadding(CompressedInput input, long size)
    {
        for (; size % 4 != 0; size++)
        {
            ThrowUnlessIntact(input.ReadByte() == 0);
        }
    }

    private static bool HasCrc32(ReadOnlySpan<byte> bytes, ReadOnlySpan<byte> stored) =>
        ReflectedCrc.Crc32.Append(0, bytes) == BinaryPrimitives.ReadUInt32LittleEndian(stored);

    private static void ThrowUnlessIntact(bool isIntact)
    {
        if (!isIntact)
        {
            throw CompressedDataException.Corrupt();
        }
    }
}
