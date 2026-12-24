using System.Buffers.Binary;

namespace Snip.Csvkit.Sqlite.Writing;

/// <summary>Numbers a new database file's pages and writes them (<c>fileformat2.html</c> 1.2). Page 1 is the schema table's root.</summary>
/// <param name="file">The empty, seekable file.</param>
/// <param name="pageSize">The size of every page.</param>
/// <param name="usableSize">The page size less the reserved bytes at each page's end, which stay zero.</param>
internal sealed class SqlitePageWriter(Stream file, int pageSize, int usableSize)
{
    private const int LockByteOffset = 0x40000000;

    /// <summary>The bytes of each page that hold content.</summary>
    internal int UsableSize => usableSize;

    /// <summary>How many pages the file has, page 1 included.</summary>
    internal uint PageCount { get; private set; } = 1;

    /// <summary>
    /// The number of a new page, which the caller must write. The page that holds the byte at 2^30 is passed over: SQLite
    /// keeps its locks there and never reads it (1.4).
    /// </summary>
    internal uint Allocate()
    {
        PageCount++;
        if (PageCount == (LockByteOffset / pageSize) + 1)
        {
            PageCount++;
        }

        return PageCount;
    }

    /// <summary>Writes one b-tree page (1.6).</summary>
    /// <param name="number">The page's number.</param>
    /// <param name="type">The b-tree page type.</param>
    /// <param name="cells">The cells in key order, which must fit.</param>
    /// <param name="rightmostChild">An interior page's last child, else null.</param>
    internal void WriteTreePage(uint number, byte type, IReadOnlyList<byte[]> cells, uint? rightmostChild)
    {
        byte[] page = new byte[pageSize];
        int header = number == 1 ? Reading.SqliteDatabaseHeader.Length : 0;
        int pointer = header + 8;
        if (rightmostChild is uint child)
        {
            BinaryPrimitives.WriteUInt32BigEndian(page.AsSpan(pointer), child);
            pointer += 4;
        }

        int contentStart = usableSize;
        foreach (byte[] cell in cells)
        {
            contentStart -= SqlitePageCells.RoomFor(cell);
            cell.CopyTo(page, contentStart);
            BinaryPrimitives.WriteUInt16BigEndian(page.AsSpan(pointer), (ushort)contentStart);
            pointer += 2;
        }

        page[header] = type;
        BinaryPrimitives.WriteUInt16BigEndian(page.AsSpan(header + 3), (ushort)cells.Count);

        // An empty 65536-byte page's content starts at 65536, which the format writes as 0, as this cast does.
        BinaryPrimitives.WriteUInt16BigEndian(page.AsSpan(header + 5), unchecked((ushort)contentStart));
        Write(number, page);
    }

    /// <summary>Writes content to a new chain of overflow pages (1.7).</summary>
    /// <returns>The chain's first page.</returns>
    internal uint WriteOverflow(ReadOnlySpan<byte> content)
    {
        uint first = Allocate();
        uint number = first;
        while (true)
        {
            byte[] page = new byte[pageSize];
            int taken = Math.Min(content.Length, usableSize - 4);
            content[..taken].CopyTo(page.AsSpan(4));
            content = content[taken..];
            uint next = content.IsEmpty ? 0 : Allocate();
            BinaryPrimitives.WriteUInt32BigEndian(page, next);
            Write(number, page);
            if (next == 0)
            {
                return first;
            }

            number = next;
        }
    }

    /// <summary>Writes the database header over page 1's first 100 bytes, which must come after the page itself.</summary>
    internal void WriteDatabaseHeader(ReadOnlySpan<byte> header)
    {
        file.Position = 0;
        file.Write(header);
    }

    private void Write(uint number, byte[] page)
    {
        file.Position = (number - 1L) * pageSize;
        file.Write(page);
    }
}
