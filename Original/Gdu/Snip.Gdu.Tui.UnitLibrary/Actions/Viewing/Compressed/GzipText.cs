using System.Buffers.Binary;
using System.IO.Compression;
using Snip.Decompression;

namespace Snip.Gdu.Tui.Actions.Viewing.Compressed;

/// <summary>
/// Decompresses a gzip file as Go's <c>compress/gzip</c> does: its members one after another, each checked against the CRC
/// and length after it, and anything else after a member refused. <see cref="GZipStream"/> passes over such data and over a
/// file that ends early.
/// </summary>
internal sealed class GzipText
{
    private const int HeaderLength = 10;
    private const int TrailerLength = 8;
    private const int LongestText = 512;
    private const byte DeflateMethod = 8;
    private const int HeaderCrcFlag = 2;
    private const int ExtraFieldFlag = 4;
    private const int NameFlag = 8;
    private const int CommentFlag = 16;

    private readonly CompressedInput input;
    private readonly byte[] text = new byte[16 * 1024];
    private uint headerCrc;

    /// <summary>Initializes a new instance of the <see cref="GzipText"/> class and reads the first member's header.</summary>
    /// <param name="file">The file.</param>
    /// <exception cref="ViewedFileException">The header is bad.</exception>
    public GzipText(Stream file)
    {
        input = new CompressedInput(file);
        try
        {
            ReadHeader();
        }
        catch (ViewedFileException failure)
        {
            throw new ViewedFileException($"error creating gzip reader: {failure.Message}");
        }
    }

    private static ReadOnlySpan<byte> Magic => [0x1F, 0x8B, DeflateMethod];

    /// <summary>The text of every member.</summary>
    /// <returns>Segments, each valid until the next is asked for.</returns>
    /// <exception cref="ViewedFileException">The file is damaged or ends early; the text before that has been given.</exception>
    public IEnumerable<ReadOnlyMemory<byte>> Decompress()
    {
        while (true)
        {
            uint crc = 0;
            uint length = 0;
            using (GzipMemberBody body = new(input))
            {
                using DeflateStream inflater = new(body, CompressionMode.Decompress);
                for (int count = Inflate(inflater, body); count > 0; count = Inflate(inflater, body))
                {
                    crc = GzipCrc32.Append(crc, text.AsSpan(0, count));
                    length += (uint)count;
                    yield return text.AsMemory(0, count);
                }
            }

            CheckTrailer(crc, length);
            if (input.IsAtEnd)
            {
                yield break;
            }

            ReadHeader();
        }
    }

    private int Inflate(DeflateStream inflater, GzipMemberBody body)
    {
        int count = 0;
        bool isCorrupt = false;
        try
        {
            count = inflater.Read(text);
        }
        catch (InvalidDataException)
        {
            isCorrupt = true;
        }

        // The inflater may refuse a body that ends early as corrupt.
        if (count == 0 && body.HasRunOut)
        {
            throw ViewedFileException.UnexpectedEnd();
        }

        return isCorrupt ? throw new ViewedFileException("flate: corrupt input") : count;
    }

    private void CheckTrailer(uint crc, uint length)
    {
        ReadOnlySpan<byte> trailer = ReadExactly(TrailerLength);
        if (BinaryPrimitives.ReadUInt32LittleEndian(trailer) != crc || BinaryPrimitives.ReadUInt32LittleEndian(trailer[4..]) != length)
        {
            throw new ViewedFileException("gzip: invalid checksum");
        }
    }

    private void ReadHeader()
    {
        headerCrc = 0;
        ReadOnlySpan<byte> header = ReadFromHeader(HeaderLength);
        if (!header.StartsWith(Magic))
        {
            throw InvalidHeader();
        }

        byte flags = header[3];
        if ((flags & ExtraFieldFlag) != 0)
        {
            ReadFromHeader(BinaryPrimitives.ReadUInt16LittleEndian(ReadFromHeader(2)));
        }

        SkipTextWhen((flags & NameFlag) != 0);
        SkipTextWhen((flags & CommentFlag) != 0);
        if ((flags & HeaderCrcFlag) != 0)
        {
            ushort expected = (ushort)headerCrc;
            if (BinaryPrimitives.ReadUInt16LittleEndian(ReadExactly(2)) != expected)
            {
                throw InvalidHeader();
            }
        }
    }

    private void SkipTextWhen(bool isPresent)
    {
        for (int length = 0; isPresent; length++)
        {
            if (length == LongestText)
            {
                throw InvalidHeader();
            }

            isPresent = ReadFromHeader(1)[0] != 0;
        }
    }

    private ReadOnlySpan<byte> ReadFromHeader(int count)
    {
        ReadOnlySpan<byte> bytes = ReadExactly(count);
        headerCrc = GzipCrc32.Append(headerCrc, bytes);
        return bytes;
    }

    private ReadOnlySpan<byte> ReadExactly(int count)
    {
        try
        {
            return input.ReadBytes(count);
        }
        catch (CompressedDataException)
        {
            throw ViewedFileException.UnexpectedEnd();
        }
    }

    private static ViewedFileException InvalidHeader() => new("gzip: invalid header");
}
