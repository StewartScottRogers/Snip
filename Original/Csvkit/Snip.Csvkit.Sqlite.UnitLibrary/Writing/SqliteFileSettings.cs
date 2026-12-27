using System.Buffers.Binary;
using System.Text;
using Snip.Csvkit.Sqlite.Reading;

namespace Snip.Csvkit.Sqlite.Writing;

/// <summary>
/// The fields of the database header (<c>fileformat2.html</c> 1.3) that a rewrite takes from the file it replaces
/// (ADR-0174); the defaults are a new file's, as SQLite makes one.
/// </summary>
internal sealed record SqliteFileSettings
{
    // 1.3.16: the version whose behaviour this library follows, 3.50.4.
    private const uint WriterVersion = 3_050_004;

    /// <summary>The size of every page in bytes.</summary>
    internal int PageSize { get; init; } = 4096;

    /// <summary>The bytes at each page's end left to extensions (1.3.4); macOS's own SQLite sets some aside.</summary>
    internal byte ReservedBytes { get; init; }

    /// <summary><c>PRAGMA auto_vacuum</c> (1.3.12).</summary>
    internal SqliteAutoVacuum AutoVacuum { get; init; }

    /// <summary>How many times the file has been changed (1.3.6).</summary>
    internal uint ChangeCounter { get; init; }

    /// <summary>How many times the schema has been changed (1.3.9).</summary>
    internal uint SchemaCookie { get; init; }

    /// <summary><c>PRAGMA default_cache_size</c> (1.3.11).</summary>
    internal uint CacheSize { get; init; }

    /// <summary>The text encoding's number: 1 for UTF-8, 2 for UTF-16le, 3 for UTF-16be (1.3.13).</summary>
    internal uint TextEncodingNumber { get; init; } = 1;

    /// <summary><c>PRAGMA user_version</c> (1.3.14).</summary>
    internal uint UserVersion { get; init; }

    /// <summary><c>PRAGMA application_id</c> (1.3.15).</summary>
    internal uint ApplicationId { get; init; }

    /// <summary>Encodes the file's text, throwing on what is not text.</summary>
    internal Encoding TextEncoding => SqliteDatabaseHeader.TextEncodingOf(TextEncodingNumber);

    /// <summary>The settings of a file that <see cref="SqliteDatabaseReader"/> has read; an empty file has a new file's.</summary>
    /// <param name="header">The file's first 100 bytes, or none.</param>
    internal static SqliteFileSettings KeptFrom(ReadOnlySpan<byte> header)
    {
        if (header.IsEmpty)
        {
            return new SqliteFileSettings();
        }

        int pageSize = BinaryPrimitives.ReadUInt16BigEndian(header[16..]);
        return new SqliteFileSettings
        {
            PageSize = pageSize == 1 ? 65536 : pageSize,
            ReservedBytes = header[20],
            AutoVacuum = AutoVacuumOf(header),
            ChangeCounter = BinaryPrimitives.ReadUInt32BigEndian(header[24..]),
            SchemaCookie = BinaryPrimitives.ReadUInt32BigEndian(header[40..]),
            CacheSize = BinaryPrimitives.ReadUInt32BigEndian(header[48..]),
            TextEncodingNumber = Math.Max(1, BinaryPrimitives.ReadUInt32BigEndian(header[56..])),
            UserVersion = BinaryPrimitives.ReadUInt32BigEndian(header[60..]),
            ApplicationId = BinaryPrimitives.ReadUInt32BigEndian(header[68..]),
        };
    }

    /// <summary>
    /// The header of the file that comes next: these settings with the change counter and the schema cookie one higher, so
    /// that a connection that has the old file's pages or schema in memory reads them again.
    /// </summary>
    /// <param name="pageCount">How many pages the file has.</param>
    /// <param name="largestRootPage">With auto-vacuum, the largest root page; without, 0.</param>
    internal byte[] ToNextHeader(uint pageCount, uint largestRootPage = 0)
    {
        byte[] header = new byte[SqliteDatabaseHeader.Length];
        "SQLite format 3\0"u8.CopyTo(header);

        // 65536 does not fit the field, which holds 1 for it (1.3.2).
        BinaryPrimitives.WriteUInt16BigEndian(header.AsSpan(16), PageSize == 65536 ? (ushort)1 : (ushort)PageSize);

        // Rollback-journal versions (1.3.3), the reserved bytes, then the payload fractions, which are fixed (1.3.5).
        byte[] formatBytes = [1, 1, ReservedBytes, 64, 32, 32];
        formatBytes.CopyTo(header, 18);

        uint changeCounter = unchecked(ChangeCounter + 1);
        WriteUInt32(header, 24, changeCounter);
        WriteUInt32(header, 28, pageCount);
        WriteUInt32(header, 40, unchecked(SchemaCookie + 1));
        WriteUInt32(header, 44, 4);
        WriteUInt32(header, 48, CacheSize);
        WriteUInt32(header, 52, largestRootPage);
        WriteUInt32(header, 56, TextEncodingNumber);
        WriteUInt32(header, 60, UserVersion);
        WriteUInt32(header, 64, AutoVacuum == SqliteAutoVacuum.Incremental ? 1u : 0);
        WriteUInt32(header, 68, ApplicationId);
        WriteUInt32(header, 92, changeCounter);
        WriteUInt32(header, 96, WriterVersion);
        return header;
    }

    // 1.3.12: offset 52 is not zero with either kind of auto-vacuum, and offset 64 says which.
    private static SqliteAutoVacuum AutoVacuumOf(ReadOnlySpan<byte> header)
    {
        if (BinaryPrimitives.ReadUInt32BigEndian(header[52..]) == 0)
        {
            return SqliteAutoVacuum.None;
        }

        return BinaryPrimitives.ReadUInt32BigEndian(header[64..]) == 0 ? SqliteAutoVacuum.Full : SqliteAutoVacuum.Incremental;
    }

    private static void WriteUInt32(byte[] header, int offset, uint value) => BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(offset), value);
}
