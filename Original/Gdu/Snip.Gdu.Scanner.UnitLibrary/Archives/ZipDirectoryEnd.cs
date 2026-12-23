using System.Buffers.Binary;

namespace Snip.Gdu.Scanner.Archives;

/// <summary>The record at the end of a zip file that tells where its central directory is, found as Go's <c>archive/zip</c> finds it.</summary>
/// <param name="Records">How many entries the central directory holds.</param>
/// <param name="DirectorySize">The central directory's size.</param>
/// <param name="DirectoryOffset">Where it says the central directory starts, counted from the start of the zip data, which other data may precede.</param>
/// <param name="Position">Where the record itself starts in the file.</param>
internal readonly record struct ZipDirectoryEnd(ulong Records, ulong DirectorySize, ulong DirectoryOffset, long Position)
{
    private const int Length = 22;
    private const int Zip64Length = 56;
    private const int Zip64LocatorLength = 20;

    // A full field sends the reader to the zip64 record.
    private bool HasFullField => Records == ushort.MaxValue || DirectorySize == uint.MaxValue || DirectoryOffset == uint.MaxValue;

    /// <summary>Finds the record in the last 65 KiB of a zip file.</summary>
    /// <param name="stream">The zip file.</param>
    /// <exception cref="UnreadableArchiveException">There is none, or it is damaged.</exception>
    public static ZipDirectoryEnd Find(Stream stream)
    {
        ZipDirectoryEnd end = FindInLast(stream, 1024) ?? FindInLast(stream, 65 * 1024) ?? throw new UnreadableArchiveException("it is not a zip file");
        return end.HasFullField && FindZip64(stream, end.Position) is long position ? ReadZip64(stream, position) : end;
    }

    private static ZipDirectoryEnd? FindInLast(Stream stream, int length)
    {
        byte[] tail = new byte[Math.Min(length, stream.Length)];
        ReadAt(stream, stream.Length - tail.Length, tail);
        int searchable = Math.Max(tail.Length - Length + 4, 0);
        int start = tail.AsSpan(0, searchable).LastIndexOf("PK\u0005\u0006"u8);
        if (start < 0)
        {
            return null;
        }

        ReadOnlySpan<byte> record = tail.AsSpan(start);
        int commentLength = BinaryPrimitives.ReadUInt16LittleEndian(record[20..]);
        return Length + commentLength > record.Length
            ? null
            : new ZipDirectoryEnd(
                BinaryPrimitives.ReadUInt16LittleEndian(record[10..]),
                BinaryPrimitives.ReadUInt32LittleEndian(record[12..]),
                BinaryPrimitives.ReadUInt32LittleEndian(record[16..]),
                stream.Length - tail.Length + start);
    }

    // Where the zip64 locator just before the record says the zip64 record is.
    private static long? FindZip64(Stream stream, long end)
    {
        if (end < Zip64LocatorLength)
        {
            return null;
        }

        Span<byte> locator = stackalloc byte[Zip64LocatorLength];
        ReadAt(stream, end - Zip64LocatorLength, locator);
        bool isOneDisk = BinaryPrimitives.ReadUInt32LittleEndian(locator[4..]) == 0 && BinaryPrimitives.ReadUInt32LittleEndian(locator[16..]) == 1;
        long position = BinaryPrimitives.ReadInt64LittleEndian(locator[8..]);
        return locator.StartsWith("PK\u0006\u0007"u8) && isOneDisk && position >= 0 ? position : null;
    }

    private static ZipDirectoryEnd ReadZip64(Stream stream, long position)
    {
        Span<byte> record = stackalloc byte[Zip64Length];
        ReadAt(stream, position, record);
        ulong size = BinaryPrimitives.ReadUInt64LittleEndian(record[40..]);
        ulong offset = BinaryPrimitives.ReadUInt64LittleEndian(record[48..]);
        return record.StartsWith("PK\u0006\u0006"u8) && size <= long.MaxValue && offset <= long.MaxValue
            ? new ZipDirectoryEnd(BinaryPrimitives.ReadUInt64LittleEndian(record[32..]), size, offset, position)
            : throw new UnreadableArchiveException("its zip64 end record is damaged");
    }

    private static void ReadAt(Stream stream, long position, Span<byte> buffer)
    {
        stream.Position = position;
        ArchiveStream.Fill(stream, buffer);
    }
}
