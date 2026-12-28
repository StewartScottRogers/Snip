using System.Buffers.Binary;

namespace Snip.Csvkit.Sqlite.Writing;

/// <summary>
/// Numbers a new database file's pages and writes them (<c>fileformat2.html</c> 1.2). Page 1 is the schema table's root. With
/// auto-vacuum it passes over the pointer-map pages' numbers and records each page's entry (1.8).
/// </summary>
/// <param name="file">The empty, seekable file.</param>
/// <param name="pageSize">The size of every page.</param>
/// <param name="usableSize">The page size less the reserved bytes at each page's end, which stay zero.</param>
/// <param name="hasPointerMap">Whether the file has pointer-map pages, as with auto-vacuum or incremental vacuum.</param>
internal sealed class SqlitePageWriter(Stream file, int pageSize, int usableSize, bool hasPointerMap = false)
{
    private const int LockByteOffset = 0x40000000;

    private readonly uint lockBytePage = (uint)(LockByteOffset / pageSize) + 1;
    private readonly SqlitePointerMap? pointerMap = hasPointerMap ? new(pageSize, usableSize, (uint)(LockByteOffset / pageSize) + 1) : null;

    /// <summary>The bytes of each page that hold content.</summary>
    internal int UsableSize => usableSize;

    /// <summary>How many pages the file has, page 1 included.</summary>
    internal uint PageCount { get; private set; } = 1;

    /// <summary>
    /// The number of a new page, which the caller must write. The page that holds the byte at 2^30 is passed over: SQLite
    /// keeps its locks there and never reads it (1.4). So are pointer-map pages, which <see cref="WritePointerMap"/> writes.
    /// </summary>
    internal uint Allocate()
    {
        do
        {
            PageCount++;
        }
        while (PageCount == lockBytePage || pointerMap?.IsMapPage(PageCount) == true);

        return PageCount;
    }

    /// <summary>The number of a new page that is a b-tree's root, which the caller must write.</summary>
    internal uint AllocateRoot()
    {
        uint number = Allocate();
        pointerMap?.Set(number, SqlitePageKind.Root, 0);
        return number;
    }

    /// <summary>Writes one b-tree page (1.6).</summary>
    /// <param name="number">The page's number.</param>
    /// <param name="type">The b-tree page type.</param>
    /// <param name="cells">The cells in key order, which must fit.</param>
    /// <param name="rightmostChild">An interior page's last child, else null.</param>
    internal void WriteTreePage(uint number, byte type, IReadOnlyList<SqliteCell> cells, uint? rightmostChild)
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
        foreach (SqliteCell cell in cells)
        {
            contentStart -= SqlitePageCells.RoomFor(cell);
            cell.Bytes.CopyTo(page, contentStart);
            BinaryPrimitives.WriteUInt16BigEndian(page.AsSpan(pointer), (ushort)contentStart);
            pointer += 2;
        }

        page[header] = type;
        BinaryPrimitives.WriteUInt16BigEndian(page.AsSpan(header + 3), (ushort)cells.Count);

        // An empty 65536-byte page's content starts at 65536, which the format writes as 0, as this cast does.
        BinaryPrimitives.WriteUInt16BigEndian(page.AsSpan(header + 5), unchecked((ushort)contentStart));
        Write(number, page);
        pointerMap?.SetPointersOf(number, cells, rightmostChild);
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

            pointerMap?.Set(next, SqlitePageKind.LaterOverflow, number);

            number = next;
        }
    }

    /// <summary>Writes the pointer-map pages, after every other page; a file without auto-vacuum has none.</summary>
    internal void WritePointerMap() => pointerMap?.WriteTo(file);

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
