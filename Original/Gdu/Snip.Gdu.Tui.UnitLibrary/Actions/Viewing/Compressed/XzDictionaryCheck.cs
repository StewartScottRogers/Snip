using System.Buffers.Binary;

namespace Snip.Gdu.Tui.Actions.Viewing.Compressed;

/// <summary>
/// gdu 6.0.0's check of an xz file before it is decompressed (<c>internal/xzcheck</c>): its streams are found from the end, and
/// a file whose structure is broken or that asks for a dictionary of more than 64 MiB is refused. Unlike gdu's it holds
/// none of the index, however long that is.
/// </summary>
/// <param name="file">The file, which can seek.</param>
internal sealed class XzDictionaryCheck(Stream file)
{
    /// <summary>The largest dictionary, in bytes, that a file may ask for.</summary>
    public const long LargestDictionary = 64L << 20;

    private const int HeaderLength = 12;
    private const int FooterLength = 12;
    private const int Lzma2FilterId = 0x21;
    private const int LargestDictionaryCode = 40;

    private readonly BufferedStream input = new(file, 4096);

    /// <summary>Checks every stream.</summary>
    /// <exception cref="ViewedFileException">It is refused, in gdu's words.</exception>
    public void ThrowUnlessReadable()
    {
        long end = file.Length;
        while (end > 0)
        {
            ThrowIf(end < 4, "xz: truncated file");
            end = ReadAt(end - 4, 4).ContainsAnyExcept((byte)0) ? CheckStream(end) : end - 4;
        }
    }

    private static long Padded(long size) => (size + 3) & ~3L;

    /// <summary>Checks the stream that ends at <paramref name="end"/>.</summary>
    /// <returns>Where it starts.</returns>
    private long CheckStream(long end)
    {
        ThrowIf(end < HeaderLength + FooterLength, "xz: truncated stream");
        byte[] footer = ReadAt(end - FooterLength, FooterLength);
        ThrowIf(!footer.AsSpan().EndsWith("YZ"u8), "xz: no stream footer");
        long indexSize = (BinaryPrimitives.ReadUInt32LittleEndian(footer.AsSpan(4)) + 1L) * 4;
        long indexStart = end - FooterLength - indexSize;
        ThrowIf(indexStart < HeaderLength, "xz: index out of the file");

        long total = 0;
        foreach (long size in ReadBlockSizes(indexStart, indexSize))
        {
            total += Padded(size);
            ThrowIf(total > indexStart - HeaderLength, "xz: blocks out of the file");
        }

        long start = indexStart - total - HeaderLength;
        long block = start + HeaderLength;
        foreach (long size in ReadBlockSizes(indexStart, indexSize))
        {
            CheckBlockHeader(block);
            block += Padded(size);
        }

        return start;
    }

    private IEnumerable<long> ReadBlockSizes(long indexStart, long indexSize)
    {
        long position = indexStart + 1;
        long end = indexStart + indexSize;
        ThrowIf(ReadAt(indexStart, 1)[0] != 0, "xz: no index");
        ulong count = ReadNumber(ref position, end, "xz: invalid index");
        ThrowIf(count > (ulong)(indexSize - 1) / 2, "xz: invalid index");
        for (; count > 0; count--)
        {
            ulong size = ReadNumber(ref position, end, "xz: invalid index record");
            ThrowIf(size > 1UL << 62, "xz: invalid index record");
            ReadNumber(ref position, end, "xz: invalid index record");
            yield return (long)size;
        }
    }

    private void CheckBlockHeader(long position)
    {
        int length = (ReadAt(position, 1)[0] + 1) * 4;
        ThrowIf(length == 4, "xz: no block header");
        long end = position + length;
        ReadAt(position, length);
        byte flags = ReadAt(position + 1, 1)[0];
        position += 2;

        // The compressed and the uncompressed size.
        foreach (int flag in (int[])[0x40, 0x80])
        {
            if ((flags & flag) != 0)
            {
                ReadNumber(ref position, end, "xz: invalid block header");
            }
        }

        for (int filters = (flags & 3) + 1; filters > 0; filters--)
        {
            CheckFilter(ref position, end);
        }
    }

    private void CheckFilter(ref long position, long end)
    {
        ulong id = ReadNumber(ref position, end, "xz: invalid filter");
        ulong length = ReadNumber(ref position, end, "xz: invalid filter");
        ThrowIf(length > (ulong)(end - position), "xz: invalid filter");
        long properties = position;
        position += (long)length;
        if (id != Lzma2FilterId)
        {
            return;
        }

        ThrowIf(length != 1, "xz: invalid LZMA2 filter");
        int code = ReadAt(properties, 1)[0];
        ThrowIf(code > LargestDictionaryCode, "lzma: invalid dictionary size code");
        long dictionary = code == LargestDictionaryCode ? uint.MaxValue : (2L | (code & 1)) << ((code / 2) + 11);
        ThrowIf(dictionary > LargestDictionary, $"xz: the dictionary asked for is too large: {dictionary >> 20} MiB");
    }

    // Go's binary.Uvarint: at most ten bytes, the last of them at most 1.
    private ulong ReadNumber(ref long position, long end, string failure)
    {
        ulong number = 0;
        for (int shift = 0; position < end && shift < 70; shift += 7)
        {
            byte value = ReadAt(position++, 1)[0];
            number |= (ulong)(value & 0x7F) << shift;
            if (value < 0x80)
            {
                return shift < 63 || value <= 1 ? number : throw new ViewedFileException(failure);
            }
        }

        throw new ViewedFileException(failure);
    }

    private byte[] ReadAt(long position, int count)
    {
        byte[] bytes = new byte[count];
        input.Position = position;
        ThrowIf(input.ReadAtLeast(bytes, count, throwOnEndOfStream: false) < count, "EOF");
        return bytes;
    }

    private static void ThrowIf(bool isRefused, string reason)
    {
        if (isRefused)
        {
            throw new ViewedFileException(reason);
        }
    }
}
