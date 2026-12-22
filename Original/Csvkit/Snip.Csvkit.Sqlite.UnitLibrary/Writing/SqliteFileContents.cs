using System.Security.Cryptography;
using Snip.Csvkit.Sqlite.Reading;

namespace Snip.Csvkit.Sqlite.Writing;

/// <summary>What tells one state of a database file from another.</summary>
/// <param name="Header">The first 100 bytes, or all of a shorter file.</param>
/// <param name="Digest">The SHA-256 of the whole file.</param>
internal sealed record SqliteFileContents(byte[] Header, byte[] Digest)
{
    /// <summary>
    /// Reads the whole file. The header is read after the rest: every commit changes the counter in it (1.3.6), so one that
    /// ran while the file was being read shows there even when the pages it changed had been read already.
    /// </summary>
    internal static SqliteFileContents Of(Stream file)
    {
        file.Position = 0;
        byte[] digest = SHA256.HashData(file);
        file.Position = 0;
        byte[] header = new byte[Math.Min(file.Length, SqliteDatabaseHeader.Length)];
        file.ReadExactly(header);
        return new SqliteFileContents(header, digest);
    }

    /// <summary>Whether both are of the same bytes.</summary>
    internal bool IsSameAs(SqliteFileContents other) =>
        Header.AsSpan().SequenceEqual(other.Header) && Digest.AsSpan().SequenceEqual(other.Digest);
}
