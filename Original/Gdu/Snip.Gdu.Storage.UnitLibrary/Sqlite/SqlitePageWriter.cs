using System.Buffers.Binary;

namespace Snip.Gdu.Storage.Sqlite;

/// <summary>Writes a new database's pages one after another; page 1, which says where the others are, comes last.</summary>
/// <param name="stream">The seekable stream the database is written to.</param>
/// <param name="lockBytePage">The page no database uses, the one that holds the file's byte at 1 GiB; tests name a nearer one.</param>
internal sealed class SqlitePageWriter(Stream stream, uint lockBytePage = SqlitePageWriter.LockBytePage)
{
    /// <summary>The page size gdu's databases have.</summary>
    public const int PageSize = 4096;

    private const uint LockBytePage = (0x40000000 / PageSize) + 1;
    private const int NextPageLength = 4;

    /// <summary>Gets the number of the last page written, so the database's page count.</summary>
    public uint LastPage { get; private set; } = 1;

    /// <summary>Writes the next page.</summary>
    /// <param name="page">Its bytes.</param>
    /// <returns>Its number.</returns>
    public uint Append(byte[] page)
    {
        LastPage = NextPage();
        WriteAt(LastPage, page);
        return LastPage;
    }

    /// <summary>Writes page 1.</summary>
    /// <param name="page">Its bytes.</param>
    public void WriteFirst(byte[] page) => WriteAt(1, page);

    /// <summary>Writes the part of a payload its cell does not hold as a chain of overflow pages.</summary>
    /// <param name="rest">That part.</param>
    /// <returns>The chain's first page.</returns>
    public uint AppendOverflow(ReadOnlySpan<byte> rest)
    {
        uint first = NextPage();
        while (rest.Length > 0)
        {
            byte[] page = new byte[PageSize];
            int length = Math.Min(rest.Length, PageSize - NextPageLength);
            rest[..length].CopyTo(page.AsSpan(NextPageLength));
            rest = rest[length..];
            uint number = NextPage();
            uint following = number + 1 == lockBytePage ? number + 2 : number + 1;
            BinaryPrimitives.WriteUInt32BigEndian(page, rest.Length > 0 ? following : 0);
            Append(page);
        }

        return first;
    }

    private uint NextPage() => LastPage + 1 == lockBytePage ? LastPage + 2 : LastPage + 1;

    private void WriteAt(uint number, byte[] page)
    {
        stream.Position = (number - 1L) * PageSize;
        stream.Write(page);
    }
}
