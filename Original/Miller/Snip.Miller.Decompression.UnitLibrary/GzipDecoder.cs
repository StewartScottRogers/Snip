using System.Buffers.Binary;
using Snip.Decompression;

namespace Snip.Miller.Decompression;

/// <summary>
/// Decodes gzip data (RFC 1952) as Go's <c>compress/gzip</c> does for mlr 6.24.0: one member after another until the data ends, each with
/// its header and checksum checked. The data is hostile: no length it declares decides how much is held.
/// </summary>
public static class GzipDecoder
{
    /// <summary>The most bytes a name or comment holds with its final zero byte, as in Go.</summary>
    private const int LongestHeaderText = 512;

    [Flags]
    private enum HeaderFields : byte
    {
        Checksum = 2,
        Extra = 4,
        Name = 8,
        Comment = 16,
    }

    /// <summary>Reads the first member's header, as Go's <c>NewReader</c> does, and decodes the rest as it is asked for.</summary>
    /// <param name="input">The compressed data.</param>
    /// <returns>The decompressed bytes in order, each segment valid until the next is asked for. At damaged data the error follows every byte before the damage.</returns>
    /// <exception cref="IOException">The data does not start with a gzip header; the message is Go's.</exception>
    /// <exception cref="CompressedDataException">The data ends inside the header.</exception>
    public static IEnumerable<ReadOnlyMemory<byte>> Decode(CompressedInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (input.IsAtEnd)
        {
            throw new IOException("EOF");
        }

        ReadHeader(input);
        return DecodeMembers(input);
    }

    private static IEnumerable<ReadOnlyMemory<byte>> DecodeMembers(CompressedInput input)
    {
        DeflateDecoder decoder = new();
        do
        {
            uint checksum = 0;
            uint length = 0;
            foreach (ReadOnlyMemory<byte> segment in decoder.DecodeStream(input))
            {
                checksum = Crc32.Append(checksum, segment.Span);
                length += (uint)segment.Length;
                yield return segment;
            }

            if (BinaryPrimitives.ReadUInt64LittleEndian(input.ReadBytes(8)) != (((ulong)length << 32) | checksum))
            {
                throw new IOException("gzip: invalid checksum");
            }
        }
        while (TryReadNextHeader(input));
    }

    private static bool TryReadNextHeader(CompressedInput input)
    {
        if (input.IsAtEnd)
        {
            return false;
        }

        ReadHeader(input);
        return true;
    }

    private static void ReadHeader(CompressedInput input)
    {
        ReadOnlySpan<byte> start = input.ReadBytes(10);
        Require(start.StartsWith((ReadOnlySpan<byte>)[0x1F, 0x8B, 8]));
        HeaderFields fields = (HeaderFields)start[3];
        uint checksum = Crc32.Append(0, start);
        if (fields.HasFlag(HeaderFields.Extra))
        {
            ReadOnlySpan<byte> length = input.ReadBytes(2);
            checksum = Crc32.Append(checksum, length);
            checksum = Crc32.Append(checksum, input.ReadBytes(BinaryPrimitives.ReadUInt16LittleEndian(length)));
        }

        checksum = fields.HasFlag(HeaderFields.Name) ? SkipText(input, checksum) : checksum;
        checksum = fields.HasFlag(HeaderFields.Comment) ? SkipText(input, checksum) : checksum;
        Require(!fields.HasFlag(HeaderFields.Checksum) || BinaryPrimitives.ReadUInt16LittleEndian(input.ReadBytes(2)) == (ushort)checksum);
    }

    /// <summary>Skips a name or comment up to its zero byte, and gives the header's checksum with it.</summary>
    private static uint SkipText(CompressedInput input, uint checksum)
    {
        ReadOnlySpan<byte> text = input.Peek(LongestHeaderText);
        int length = text.IndexOf((byte)0) + 1;
        Require(length > 0 || text.Length < LongestHeaderText);

        // Without a zero byte fewer bytes are left than this asks for, so reading them says that the data ends too early.
        return Crc32.Append(checksum, input.ReadBytes(length > 0 ? length : LongestHeaderText));
    }

    private static void Require(bool isSound)
    {
        if (!isSound)
        {
            throw new IOException("gzip: invalid header");
        }
    }
}
