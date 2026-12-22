using System.Buffers.Binary;
using Snip.Csvkit.Arguments.Input.Decompression;

namespace Snip.Csvkit.Arguments.UnitTests.Input.Decompression;

/// <summary>
/// Writes an xz stream of one block in which any field can be made wrong while the CRCs stay right. As created it
/// holds <c>a</c> in an uncompressed LZMA2 chunk, without an integrity check.
/// </summary>
internal sealed class XzTestStream
{
    /// <summary>A block's fields after its size byte: no optional field, then LZMA2 with a 4 KiB window.</summary>
    internal static readonly byte[] PlainBlockFields = [0x00, 0x21, 0x01, 0x00];

    /// <summary>LZMA2 data: the letter <c>a</c> uncompressed.</summary>
    internal static readonly byte[] LetterChunk = [0x01, 0x00, 0x00, (byte)'a', 0x00];

    internal byte[] HeaderFlags { get; init; } = [0, 0];

    internal byte[] FooterFlags { get; init; } = [0, 0];

    internal byte[] BlockFields { get; init; } = PlainBlockFields;

    internal byte[] Data { get; init; } = LetterChunk;

    internal byte Padding { get; init; }

    internal byte[] Check { get; init; } = [];

    internal int TextLength { get; init; } = 1;

    internal int IndexCount { get; init; } = 1;

    internal int IndexSizeError { get; init; }

    internal int IndexTextLengthError { get; init; }

    internal byte IndexPadding { get; init; }

    internal int FooterIndexSizeError { get; init; }

    internal byte[] ToBytes()
    {
        byte[] block = WithCrc32([.. ToWholeWords([(byte)((BlockFields.Length + 4) / 4), .. BlockFields], 0)]);
        int unpaddedSize = block.Length + Data.Length + Check.Length;
        byte[] index = WithCrc32(ToWholeWords([0, (byte)IndexCount, .. Integer(unpaddedSize + IndexSizeError), .. Integer(TextLength + IndexTextLengthError)], IndexPadding));
        byte[] indexWords = new byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(indexWords, (index.Length / 4) - 1 + FooterIndexSizeError);
        byte[] footer = [.. indexWords, .. FooterFlags];
        return [.. XzStream.HeaderMagic, .. WithCrc32(HeaderFlags), .. block, .. ToWholeWords(Data, Padding), .. Check, .. index, .. Crc32(footer), .. footer, .. "YZ"u8];
    }

    internal static byte[] Integer(int value) => value < 0x80 ? [(byte)value] : [(byte)(value | 0x80), .. Integer(value >> 7)];

    private static byte[] ToWholeWords(byte[] bytes, byte padding) => [.. bytes, .. Enumerable.Repeat(padding, -bytes.Length & 3)];

    private static byte[] WithCrc32(byte[] bytes) => [.. bytes, .. Crc32(bytes)];

    private static byte[] Crc32(byte[] bytes) => BitConverter.GetBytes((uint)ReflectedCrc.Crc32.Compute(bytes));
}
