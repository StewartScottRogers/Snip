using System.Buffers.Binary;
using System.Text;

namespace Snip.Gdu.Scanner.Archives;

/// <summary>
/// Reads the entries a zip file's central directory lists, as Go's <c>archive/zip</c> reads them. No entry's data is
/// read or decompressed.
/// </summary>
internal static class ZipCentralDirectory
{
    private const int HeaderLength = 46;
    private const int UnixFileType = 0xf000;
    private const int UnixDirectory = 0x4000;
    private const int MsDosDirectory = 0x10;

    /// <summary>Lists the entries, in the order the central directory holds them.</summary>
    /// <param name="stream">The zip file, which can seek.</param>
    /// <exception cref="UnreadableArchiveException">It is not a whole zip file.</exception>
    public static IEnumerable<ZipEntry> ReadEntries(Stream stream)
    {
        ZipDirectoryEnd end = ZipDirectoryEnd.Find(stream);
        stream.Position = StartOf(stream, end);
        ulong count = 0;
        while (TryReadEntry(stream) is ZipEntry entry)
        {
            count++;
            yield return entry;
        }

        // The end record of an archive with more entries than 16 bits can count holds the count's low bits.
        if ((ushort)count != (ushort)end.Records)
        {
            throw new UnreadableArchiveException("its central directory is damaged");
        }
    }

    // The central directory ends where the end record starts, so data put before the zip data moves both. A file whose
    // end record is wrong about that is read from the offset it gives when an entry is there.
    private static long StartOf(Stream stream, ZipDirectoryEnd end)
    {
        long start = end.Position - (long)end.DirectorySize;
        if (start < 0 || start >= stream.Length)
        {
            throw new UnreadableArchiveException("its central directory lies outside it");
        }

        long offset = (long)end.DirectoryOffset;
        return start > offset && HasEntryAt(stream, offset) ? offset : start;
    }

    private static bool HasEntryAt(Stream stream, long offset)
    {
        stream.Position = offset;
        return TryReadEntry(stream) is not null;
    }

    // Null at the first thing that is not a whole entry.
    private static ZipEntry? TryReadEntry(Stream stream)
    {
        Span<byte> header = stackalloc byte[HeaderLength];
        if (stream.ReadAtLeast(header, HeaderLength, throwOnEndOfStream: false) < HeaderLength || !header.StartsWith("PK\u0001\u0002"u8))
        {
            return null;
        }

        int nameLength = BinaryPrimitives.ReadUInt16LittleEndian(header[28..]);
        int extraLength = BinaryPrimitives.ReadUInt16LittleEndian(header[30..]);
        byte[] rest = new byte[nameLength + extraLength + BinaryPrimitives.ReadUInt16LittleEndian(header[32..])];
        if (stream.ReadAtLeast(rest, rest.Length, throwOnEndOfStream: false) < rest.Length)
        {
            return null;
        }

        ZipExtraFields extra = ZipExtraFields.Read(
            rest.AsSpan(nameLength, extraLength),
            BinaryPrimitives.ReadUInt32LittleEndian(header[24..]),
            BinaryPrimitives.ReadUInt32LittleEndian(header[20..]),
            BinaryPrimitives.ReadUInt32LittleEndian(header[42..]));
        string path = Encoding.UTF8.GetString(rest, 0, nameLength);
        return extra.IsMalformed ? null : ToEntry(header, path, extra);
    }

    private static ZipEntry ToEntry(ReadOnlySpan<byte> header, string path, ZipExtraFields extra)
    {
        DateTimeOffset modified = extra.ModificationTime
            ?? ArchiveTime.FromMsDos(BinaryPrimitives.ReadUInt16LittleEndian(header[14..]), BinaryPrimitives.ReadUInt16LittleEndian(header[12..]));
        bool isDirectory = path.EndsWith('/') || HasDirectoryAttribute(header[5], BinaryPrimitives.ReadUInt32LittleEndian(header[38..]));
        return new ZipEntry(path, isDirectory, ToLong(extra.Size), ToLong(extra.CompressedSize), modified);
    }

    // What the attributes mean depends on the system the entry was made on.
    private static bool HasDirectoryAttribute(byte system, uint attributes)
    {
        ReadOnlySpan<byte> unixAndMacOS = [3, 19];
        ReadOnlySpan<byte> msDosAndWindows = [0, 11, 14];
        return unixAndMacOS.Contains(system)
            ? ((attributes >> 16) & UnixFileType) == UnixDirectory
            : msDosAndWindows.Contains(system) && (attributes & MsDosDirectory) != 0;
    }

    private static long ToLong(ulong size) => (long)Math.Min(size, long.MaxValue);
}
