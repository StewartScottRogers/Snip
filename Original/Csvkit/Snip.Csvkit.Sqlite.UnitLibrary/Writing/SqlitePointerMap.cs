using System.Buffers.Binary;

namespace Snip.Csvkit.Sqlite.Writing;

/// <summary>
/// The pointer-map pages of an auto-vacuum or incremental-vacuum database (<c>fileformat2.html</c> 1.8): which page numbers
/// they take, and for every other page from 3 on what kind it is and which page points to it.
/// </summary>
/// <param name="pageSize">The size of every page.</param>
/// <param name="usableSize">The page size less the reserved bytes at each page's end.</param>
/// <param name="lockBytePage">The page SQLite never uses (1.4).</param>
internal sealed class SqlitePointerMap(int pageSize, int usableSize, uint lockBytePage)
{
    private const int EntryLength = 5;

    // A pointer-map page and the pages whose entries it holds.
    private readonly uint pagesPerMapPage = (uint)(usableSize / EntryLength) + 1;

    private readonly Dictionary<uint, byte[]> mapPages = [];

    /// <summary>Whether a page number, 2 or more, is a pointer-map page's.</summary>
    internal bool IsMapPage(uint number) => number == MapPageOf(number);

    /// <summary>Records a page's entry.</summary>
    /// <param name="number">The page, which is neither page 1 nor a pointer-map page.</param>
    /// <param name="kind">What the page is.</param>
    /// <param name="parent">The page that points to it; 0 for a root.</param>
    internal void Set(uint number, SqlitePageKind kind, uint parent)
    {
        uint mapPage = MapPageOf(number);
        if (!mapPages.TryGetValue(mapPage, out byte[]? entries))
        {
            entries = new byte[pageSize];
            mapPages.Add(mapPage, entries);
        }

        Span<byte> entry = entries.AsSpan((int)(number - mapPage - 1) * EntryLength, EntryLength);
        entry[0] = (byte)kind;
        BinaryPrimitives.WriteUInt32BigEndian(entry[1..], parent);
    }

    /// <summary>Records the entries of the pages a b-tree page points to: its cells' overflow chains and its children.</summary>
    /// <param name="number">The b-tree page.</param>
    /// <param name="cells">Its cells; an interior page's begin with their child's number.</param>
    /// <param name="rightmostChild">An interior page's last child, else null.</param>
    internal void SetPointersOf(uint number, IReadOnlyList<SqliteCell> cells, uint? rightmostChild)
    {
        foreach (SqliteCell cell in cells)
        {
            if (cell.OverflowPage != 0)
            {
                Set(cell.OverflowPage, SqlitePageKind.FirstOverflow, number);
            }
        }

        if (rightmostChild is uint last)
        {
            SetChildren(number, cells, last);
        }
    }

    private void SetChildren(uint number, IReadOnlyList<SqliteCell> cells, uint last)
    {
        foreach (SqliteCell cell in cells)
        {
            Set(BinaryPrimitives.ReadUInt32BigEndian(cell.Bytes), SqlitePageKind.Child, number);
        }

        Set(last, SqlitePageKind.Child, number);
    }

    /// <summary>Writes every pointer-map page that has an entry at its place in the file.</summary>
    internal void WriteTo(Stream file)
    {
        foreach ((uint number, byte[] entries) in mapPages)
        {
            file.Position = (number - 1L) * pageSize;
            file.Write(entries);
        }
    }

    // 1.8: the first is page 2; one that would be the lock-byte page is the page after it.
    private uint MapPageOf(uint number)
    {
        uint home = ((number - 2) / pagesPerMapPage * pagesPerMapPage) + 2;
        return home == lockBytePage ? home + 1 : home;
    }
}
