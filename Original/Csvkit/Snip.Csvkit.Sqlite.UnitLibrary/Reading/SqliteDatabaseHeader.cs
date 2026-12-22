using System.Buffers.Binary;
using System.Text;
using Snip.Csvkit.Sql;

namespace Snip.Csvkit.Sqlite.Reading;

/// <summary>What the 100-byte database header (<c>fileformat2.html</c> 1.3) says about reading the rest of the file.</summary>
/// <param name="PageSize">The size of every page in bytes: a power of two from 512 to 65536 (1.3.2).</param>
/// <param name="UsableSize">The page size less the reserved bytes at each page's end: at least 480 (1.3.4).</param>
/// <param name="PageCount">How many whole pages the file holds.</param>
/// <param name="TextEncoding">Decodes the file's text, throwing on bytes that are not text in it (1.3.13).</param>
internal sealed record SqliteDatabaseHeader(int PageSize, int UsableSize, long PageCount, Encoding TextEncoding)
{
    /// <summary>The header's length; the schema table's root page follows it on page 1.</summary>
    internal const int Length = 100;

    private const int WriteAheadLogVersion = 2;
    private const int LargestSchemaFormat = 4;
    private const int SmallestUsableSize = 480;

    /// <summary>Reads and checks the header of a file that is not empty.</summary>
    /// <exception cref="SqlException">The file is not a database, is cut short, or is of a kind this reader refuses.</exception>
    internal static SqliteDatabaseHeader Read(Stream file)
    {
        byte[] bytes = new byte[Length];
        file.Position = 0;
        int read = file.ReadAtLeast(bytes, Length, throwOnEndOfStream: false);
        if (!bytes.AsSpan().StartsWith("SQLite format 3\0"u8))
        {
            throw SqliteErrors.NotADatabase();
        }

        if (read < Length)
        {
            throw SqliteErrors.Malformed();
        }

        RequireReadableVersion(bytes);
        int pageSize = PageSizeOf(bytes);
        int usableSize = UsableSizeOf(bytes, pageSize);
        long pageCount = PageCountOf(bytes, file.Length / pageSize);
        return new SqliteDatabaseHeader(pageSize, usableSize, pageCount, TextEncodingOf(UInt32At(bytes, 56)));
    }

    /// <summary>
    /// The encoding a header's text encoding number means (1.3.13), throwing on what is not text in it. Zero is what a
    /// database with no tables yet holds (observed: PRAGMA user_version=5 on a new file).
    /// </summary>
    /// <exception cref="SqlException">There is no such encoding.</exception>
    internal static Encoding TextEncodingOf(uint number) => number switch
    {
        0 or 1 => new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true),
        2 => new UnicodeEncoding(bigEndian: false, byteOrderMark: false, throwOnInvalidBytes: true),
        3 => new UnicodeEncoding(bigEndian: true, byteOrderMark: false, throwOnInvalidBytes: true),
        uint other => throw new SqlException($"unsupported text encoding: {other}"),
    };

    // 1.3.3: a read version past 2 cannot be read. Version 2 is write-ahead logging, whose newest pages may be in a
    // separate -wal file that this reader is not given.
    private static void RequireReadableVersion(byte[] bytes)
    {
        int writeVersion = bytes[18];
        int readVersion = bytes[19];
        if (readVersion > WriteAheadLogVersion)
        {
            throw SqliteErrors.NotADatabase();
        }

        if (readVersion == WriteAheadLogVersion || writeVersion == WriteAheadLogVersion)
        {
            throw new SqlException("database is in write-ahead log (WAL) mode, which is not supported; run PRAGMA journal_mode=DELETE on it with sqlite3 first");
        }

        // 1.3.10; the text is SQLite's (observed).
        if (UInt32At(bytes, 44) > LargestSchemaFormat)
        {
            throw new SqlException("unsupported file format");
        }
    }

    private static int PageSizeOf(byte[] bytes)
    {
        int written = BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(16));
        int pageSize = written == 1 ? 65536 : written;
        return pageSize >= 512 && int.IsPow2(pageSize) ? pageSize : throw SqliteErrors.NotADatabase();
    }

    // 1.3.4 and 1.3.5: the payload fractions must be 64, 32 and 32.
    private static int UsableSizeOf(byte[] bytes, int pageSize)
    {
        int usableSize = pageSize - bytes[20];
        return usableSize >= SmallestUsableSize && bytes.AsSpan(21, 3).SequenceEqual<byte>([64, 32, 32])
            ? usableSize
            : throw SqliteErrors.NotADatabase();
    }

    // 1.3.7: the header's own page count is valid when it is not zero and the change counter (offset 24) equals
    // version-valid-for (offset 92). A file with fewer pages than that has been cut short.
    private static long PageCountOf(byte[] bytes, long pagesInFile)
    {
        bool isValid = UInt32At(bytes, 24) == UInt32At(bytes, 92);
        long needed = isValid ? Math.Max(1, UInt32At(bytes, 28)) : 1;
        return pagesInFile >= needed ? pagesInFile : throw SqliteErrors.Malformed();
    }

    private static uint UInt32At(byte[] bytes, int offset) => BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(offset));
}
