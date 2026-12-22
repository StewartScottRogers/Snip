using System.Buffers.Binary;
using Snip.Csvkit.Sqlite.Reading;

namespace Snip.Csvkit.Sqlite.Writing;

/// <summary>
/// Writes whole b-trees (<c>fileformat2.html</c> 1.6) from the bottom up: leaves filled in key order, then levels of
/// interior pages over them until one page, the root, holds the rest.
/// </summary>
internal sealed class SqliteTreeWriter(SqlitePageWriter pages)
{
    private const byte IndexInterior = 0x02;
    private const byte TableInterior = 0x05;
    private const byte IndexLeaf = 0x0A;
    private const byte TableLeaf = 0x0D;

    private const int InteriorHeaderLength = 12;
    private const int PointerAndChildLength = 6;

    // 1.6: every interior page but a root has two keys or more, so three children.
    private const int FewestChildren = 3;

    /// <summary>Writes a table's rows, given in rowid order.</summary>
    /// <param name="rows">Each row's rowid and record.</param>
    /// <param name="isSchemaTable">Whether this is <c>sqlite_schema</c>, whose root is page 1, behind the database header.</param>
    /// <returns>The root page.</returns>
    internal uint WriteTable(IEnumerable<(long RowId, byte[] Record)> rows, bool isSchemaTable = false)
    {
        SqliteTreeRoot root = isSchemaTable ? new(1, pages.UsableSize - SqliteDatabaseHeader.Length) : new(null, pages.UsableSize);
        List<SqliteTreeNode> leaves = [];
        SqlitePageCells leaf = new(pages.UsableSize);
        long lastRowId = 0;
        foreach ((long rowId, byte[] record) in rows)
        {
            byte[] cell = [.. SqliteVarintEncoder.Encode(record.Length), .. SqliteVarintEncoder.Encode(rowId), .. SpillPayload(record, SqlitePayload.LargestLocalInTableLeaf(pages.UsableSize))];
            if (!leaf.TryAdd(cell))
            {
                leaves.Add(new SqliteTreeNode(WriteNew(TableLeaf, leaf.Cells), SqliteVarintEncoder.Encode(lastRowId)));
                leaf = new SqlitePageCells(pages.UsableSize);
                leaf.TryAdd(cell);
            }

            lastRowId = rowId;
        }

        return WriteAbove(leaves, leaf, root, TableLeaf, TableInterior);
    }

    /// <summary>Writes an index's entries, given in the index's order. An entry is on a leaf or on an interior page, never both.</summary>
    /// <param name="records">Each entry's record: its key, then its rowid.</param>
    /// <returns>The root page.</returns>
    internal uint WriteIndex(IReadOnlyList<byte[]> records)
    {
        List<SqliteTreeNode> leaves = [];
        SqlitePageCells leaf = new(pages.UsableSize);
        for (int index = 0; index < records.Count; index++)
        {
            byte[] record = records[index];
            byte[] cell = [.. SqliteVarintEncoder.Encode(record.Length), .. SpillPayload(record, LargestLocalInIndex())];
            if (leaf.TryAdd(cell))
            {
                continue;
            }

            // The entry that does not fit parts this leaf from the next one. The last entry of all must be on a leaf, or
            // there would be none to its right, so the entry before it does instead.
            bool isLast = index == records.Count - 1;
            byte[] separator = isLast ? leaf.RemoveLast() : cell;
            leaves.Add(new SqliteTreeNode(WriteNew(IndexLeaf, leaf.Cells), separator));
            leaf = new SqlitePageCells(pages.UsableSize);
            if (isLast)
            {
                leaf.TryAdd(cell);
            }
        }

        return WriteAbove(leaves, leaf, new SqliteTreeRoot(null, pages.UsableSize), IndexLeaf, IndexInterior);
    }

    // 1.6: X for an index page is ((U-12)*64/255)-23, so that four cells always fit.
    private int LargestLocalInIndex() => ((pages.UsableSize - 12) * 64 / 255) - 23;

    /// <summary>The part of a payload its cell holds, then, when that is not all, the first page of the overflow chain with the rest.</summary>
    private byte[] SpillPayload(byte[] payload, int largestLocal)
    {
        int local = SqlitePayload.LocalLength(payload.Length, pages.UsableSize, largestLocal);
        return local == payload.Length ? payload : [.. payload.AsSpan(0, local), .. BigEndian(pages.WriteOverflow(payload.AsSpan(local)))];
    }

    /// <summary>Writes the last leaf and what goes over the leaves; a tree of one leaf that fits the root page is that page.</summary>
    private uint WriteAbove(List<SqliteTreeNode> leaves, SqlitePageCells lastLeaf, SqliteTreeRoot root, byte leafType, byte interiorType)
    {
        if (leaves.Count == 0 && lastLeaf.Length <= root.Capacity)
        {
            return WriteRoot(root, leafType, lastLeaf.Cells, null);
        }

        List<SqliteTreeNode> level = [.. leaves, new SqliteTreeNode(WriteNew(leafType, lastLeaf.Cells), [])];
        while (KeysThatFit(level, 0, root.Capacity) < level.Count - 1)
        {
            level = WriteLevel(level, interiorType);
        }

        // Page 1 has less room than its child, so it may be left with that one child and no keys, as SQLite leaves it (observed).
        return WriteRoot(root, interiorType, InteriorCells(level, 0, level.Count - 1), level[^1].Page);
    }

    private List<SqliteTreeNode> WriteLevel(List<SqliteTreeNode> children, byte interiorType)
    {
        List<SqliteTreeNode> parents = [];
        int start = 0;
        while (start < children.Count)
        {
            int keys = KeysThatFit(children, start, pages.UsableSize);
            int childrenLeft = children.Count - start - keys - 1;
            if (childrenLeft > 0)
            {
                // At least four keys fit, so at least two stay.
                keys -= Math.Max(0, FewestChildren - childrenLeft);
            }

            SqliteTreeNode rightmost = children[start + keys];
            parents.Add(new SqliteTreeNode(WriteNew(interiorType, InteriorCells(children, start, keys), rightmost.Page), rightmost.Separator));
            start += keys + 1;
        }

        return parents;
    }

    /// <summary>How many keys, each with the child before it, fit one page from a child on; the page's last child has no key.</summary>
    private static int KeysThatFit(List<SqliteTreeNode> children, int start, int capacity)
    {
        int length = InteriorHeaderLength;
        int keys = 0;
        while (start + keys < children.Count - 1)
        {
            length += PointerAndChildLength + children[start + keys].Separator.Length;
            if (length > capacity)
            {
                break;
            }

            keys++;
        }

        return keys;
    }

    private static byte[][] InteriorCells(List<SqliteTreeNode> children, int start, int keys) =>
        [.. children.Skip(start).Take(keys).Select(child => (byte[])[.. BigEndian(child.Page), .. child.Separator])];

    private uint WriteRoot(SqliteTreeRoot root, byte type, IReadOnlyList<byte[]> cells, uint? rightmostChild)
    {
        uint number = root.Page ?? pages.Allocate();
        pages.WriteTreePage(number, type, cells, rightmostChild);
        return number;
    }

    private uint WriteNew(byte type, IReadOnlyList<byte[]> cells, uint? rightmostChild = null)
    {
        uint number = pages.Allocate();
        pages.WriteTreePage(number, type, cells, rightmostChild);
        return number;
    }

    private static byte[] BigEndian(uint value)
    {
        byte[] bytes = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(bytes, value);
        return bytes;
    }

    /// <summary>Where a tree's root goes: a page already numbered, or a new one.</summary>
    /// <param name="Page">The page, or null for a new one.</param>
    /// <param name="Capacity">The bytes it has for its b-tree header, cell pointers and cells.</param>
    private readonly record struct SqliteTreeRoot(uint? Page, int Capacity);
}
