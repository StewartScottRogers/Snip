using System.Buffers.Binary;

namespace Snip.Csvkit.Sqlite.Reading;

/// <summary>
/// One page of a b-tree (<c>fileformat2.html</c> 1.6): of a table's, an interior page of child pointers or a leaf of rows; of an
/// index's, an interior page of child pointers and records or a leaf of records. Cells are read in key order through the cell
/// pointer array. No cell may start outside the cell area, and the cells together may not be larger than the page, which a page
/// whose pointers share one cell would be.
/// </summary>
internal sealed class SqliteTreePage
{
    private const byte IndexInterior = 0x02;
    private const byte TableInterior = 0x05;
    private const byte IndexLeaf = 0x0A;
    private const byte TableLeaf = 0x0D;

    private readonly byte[] page;
    private readonly int pointersStart;
    private readonly int cellCount;
    private int unclaimedBytes;

    /// <summary>Reads the page header.</summary>
    /// <param name="page">The page's usable bytes.</param>
    /// <param name="headerStart">Where the b-tree header starts: 100 on page 1, else 0.</param>
    /// <param name="isIndex">Whether the page must be an index b-tree's, else a table's.</param>
    /// <exception cref="Sql.SqlException">It is a page of another kind, or its cell pointers do not fit it.</exception>
    internal SqliteTreePage(byte[] page, int headerStart, bool isIndex = false)
    {
        this.page = page;
        IsLeaf = isIndex ? IsLeafKind(page[headerStart], IndexLeaf, IndexInterior) : IsLeafKind(page[headerStart], TableLeaf, TableInterior);
        cellCount = BinaryPrimitives.ReadUInt16BigEndian(page.AsSpan(headerStart + 3));
        RightmostChild = IsLeaf ? 0 : BinaryPrimitives.ReadUInt32BigEndian(page.AsSpan(headerStart + 8));
        pointersStart = headerStart + (IsLeaf ? 8 : 12);
        unclaimedBytes = page.Length - pointersStart - (2 * cellCount);
        if (unclaimedBytes < 0)
        {
            throw SqliteErrors.Malformed();
        }
    }

    /// <summary>Whether the page holds rows rather than child pointers.</summary>
    internal bool IsLeaf { get; }

    /// <summary>An interior page's last child, whose keys are past every cell's.</summary>
    internal long RightmostChild { get; }

    /// <summary>A table's interior page's children, from the smallest keys to the largest.</summary>
    internal List<long> ReadChildren()
    {
        List<long> children = [];
        foreach (int start in ReadCellStarts())
        {
            // A cell is a 4-byte page number and a varint key, which a scan of the whole tree does not need.
            int end = start + 4;
            SqliteVarint.Read(page, ref end);
            Claim(end - start);
            children.Add(BinaryPrimitives.ReadUInt32BigEndian(page.AsSpan(start)));
        }

        children.Add(RightmostChild);
        return children;
    }

    /// <summary>An index page's records in the index's order, each with the child before it, or null on a leaf.</summary>
    internal IEnumerable<(long? Child, byte[] Record)> ReadIndexRecords(SqlitePages pages)
    {
        foreach (int start in ReadCellStarts())
        {
            int offset = IsLeaf ? start : start + 4;
            long payloadLength = SqliteVarint.Read(page, ref offset);
            byte[] record = SqlitePayload.Read(pages, page, payloadLength, SqlitePayload.LargestLocalInIndex(pages.UsableSize), ref offset);
            Claim(offset - start);
            yield return (IsLeaf ? null : BinaryPrimitives.ReadUInt32BigEndian(page.AsSpan(start)), record);
        }
    }

    /// <summary>A table's leaf's rows, in rowid order.</summary>
    internal IEnumerable<SqliteTreeRow> ReadRows(SqlitePages pages)
    {
        foreach (int start in ReadCellStarts())
        {
            int offset = start;
            long payloadLength = SqliteVarint.Read(page, ref offset);
            long rowId = SqliteVarint.Read(page, ref offset);
            byte[] payload = SqlitePayload.Read(pages, page, payloadLength, SqlitePayload.LargestLocalInTableLeaf(pages.UsableSize), ref offset);
            Claim(offset - start);
            yield return new SqliteTreeRow(rowId, payload);
        }
    }

    private static bool IsLeafKind(byte kind, byte leaf, byte interior) =>
        kind == leaf || (kind == interior ? false : throw SqliteErrors.Malformed());

    private IEnumerable<int> ReadCellStarts()
    {
        int pointersEnd = pointersStart + (2 * cellCount);
        for (int pointer = pointersStart; pointer < pointersEnd; pointer += 2)
        {
            int start = BinaryPrimitives.ReadUInt16BigEndian(page.AsSpan(pointer));
            yield return start >= pointersEnd ? start : throw SqliteErrors.Malformed();
        }
    }

    private void Claim(int length)
    {
        unclaimedBytes -= length;
        if (unclaimedBytes < 0)
        {
            throw SqliteErrors.Malformed();
        }
    }
}
