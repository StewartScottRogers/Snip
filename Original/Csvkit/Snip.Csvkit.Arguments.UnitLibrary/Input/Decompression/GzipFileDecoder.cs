using System.Buffers.Binary;
using System.IO.Compression;
using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Arguments.Input.Decompression;

/// <summary>
/// Decompresses a whole <c>.gz</c> file as CPython 3.14.11's <c>_GzipReader</c> reads one (<c>Lib/gzip.py</c> lines
/// 478-623): its members one after another, each checked against the CRC and length after it, with zero bytes allowed
/// after each. Anything else after a member is <c>gzip.BadGzipFile</c>.
/// </summary>
/// <remarks>
/// <see cref="GZipStream"/> reads several members itself, but it ignores data after them, does not report a file that ends
/// early and gives one error for every fault. So each member's body goes through a <see cref="DeflateStream"/> of its own.
/// </remarks>
internal sealed class GzipFileDecoder
{
    private const byte DeflateMethod = 8;
    private const int HeaderCrcFlag = 2;
    private const int ExtraFieldFlag = 4;
    private const int NameFlag = 8;
    private const int CommentFlag = 16;
    private const int TrailerLength = 8;

    private readonly byte[] file;
    private readonly DecompressedOutput output;
    private readonly byte[] text = new byte[16 * 1024];
    private int position;

    private GzipFileDecoder(byte[] file, int maximumLength)
    {
        this.file = file;
        output = new DecompressedOutput(maximumLength);
    }

    private static ReadOnlySpan<byte> Magic => [0x1F, 0x8B];

    /// <summary>Decompresses every member of a file.</summary>
    /// <param name="file">The file.</param>
    /// <param name="maximumLength">The most bytes the members together may decompress to.</param>
    /// <exception cref="PythonException">The data is bad, truncated or too long.</exception>
    internal static byte[] Decompress(byte[] file, int maximumLength)
    {
        GzipFileDecoder decoder = new(file, maximumLength);
        while (decoder.TryReadHeader())
        {
            decoder.ReadBodyAndTrailer();
        }

        return decoder.output.ToArray();
    }

    /// <summary><c>_read_gzip_header</c>, which reads but does not check the header's own CRC.</summary>
    /// <returns>Whether there is another member.</returns>
    private bool TryReadHeader()
    {
        ReadOnlySpan<byte> magic = file.AsSpan(position, Math.Min(Magic.Length, file.Length - position));
        if (magic.IsEmpty)
        {
            return false;
        }

        if (!magic.SequenceEqual(Magic))
        {
            throw BadGzipFile($"Not a gzipped file ({PythonStrings.BytesRepr(magic)})");
        }

        position += Magic.Length;
        ReadOnlySpan<byte> fields = ReadExactly(8);
        if (fields[0] != DeflateMethod)
        {
            throw BadGzipFile("Unknown compression method");
        }

        SkipOptionalFields(fields[1]);
        return true;
    }

    private void SkipOptionalFields(byte flags)
    {
        if ((flags & ExtraFieldFlag) != 0)
        {
            ReadExactly(BinaryPrimitives.ReadUInt16LittleEndian(ReadExactly(2)));
        }

        if ((flags & NameFlag) != 0)
        {
            SkipZeroTerminatedText();
        }

        if ((flags & CommentFlag) != 0)
        {
            SkipZeroTerminatedText();
        }

        if ((flags & HeaderCrcFlag) != 0)
        {
            ReadExactly(2);
        }
    }

    private void SkipZeroTerminatedText()
    {
        int length = file.AsSpan(position).IndexOf((byte)0);
        position = length < 0 ? file.Length : position + length + 1;
    }

    private void ReadBodyAndTrailer()
    {
        int start = output.Length;
        uint crc = 0;
        using GzipMemberBody body = new(file, position, file.Length - TrailerLength - 1);
        Inflate(body, read =>
        {
            crc = GzipCrc32.Append(crc, read.Span);
            output.Write(read.Span);
        });
        position = body.IsEndExact ? body.FilePosition : FindEnd(body.LastBlockStart);
        CheckTrailer(crc, (uint)(output.Length - start));
        SkipZeroPadding();
    }

    /// <summary>
    /// Finds where a member's body ends inside the last block it was given. <see cref="DeflateStream"/> does not say how much
    /// of a block it used, so the body, known to be good and within the limit, is inflated again with that block given byte by byte.
    /// </summary>
    private int FindEnd(int lastBlockStart)
    {
        using GzipMemberBody body = new(file, position, lastBlockStart);
        Inflate(body, _ => { });
        return body.FilePosition;
    }

    private void Inflate(GzipMemberBody body, Action<ReadOnlyMemory<byte>> receive)
    {
        try
        {
            using DeflateStream inflater = new(body, CompressionMode.Decompress, leaveOpen: true);
            for (int count = inflater.Read(text); count > 0; count = inflater.Read(text))
            {
                receive(text.AsMemory(0, count));
            }
        }
        catch (InvalidDataException)
        {
            throw new PythonException("zlib.error", "Error -3 while decompressing data: invalid data");
        }

        if (body.HasRunOut)
        {
            throw CompressedDataErrors.Truncated();
        }
    }

    /// <summary>The first part of <c>_read_eof</c>. The stored length only has to match: nothing is sized by it.</summary>
    private void CheckTrailer(uint crc, uint length)
    {
        ReadOnlySpan<byte> trailer = ReadExactly(TrailerLength);
        uint storedCrc = BinaryPrimitives.ReadUInt32LittleEndian(trailer);
        if (storedCrc != crc)
        {
            throw BadGzipFile($"CRC check failed 0x{storedCrc:x} != 0x{crc:x}");
        }

        if (BinaryPrimitives.ReadUInt32LittleEndian(trailer[4..]) != length)
        {
            throw BadGzipFile("Incorrect length of data produced");
        }
    }

    private void SkipZeroPadding()
    {
        int length = file.AsSpan(position).IndexOfAnyExcept((byte)0);
        position = length < 0 ? file.Length : position + length;
    }

    private ReadOnlySpan<byte> ReadExactly(int count)
    {
        if (count > file.Length - position)
        {
            throw CompressedDataErrors.Truncated();
        }

        position += count;
        return file.AsSpan(position - count, count);
    }

    private static PythonException BadGzipFile(string message) => new("gzip.BadGzipFile", message);
}
