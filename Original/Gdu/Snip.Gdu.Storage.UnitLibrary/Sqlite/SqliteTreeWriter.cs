using System.Buffers.Binary;

namespace Snip.Gdu.Storage.Sqlite;

/// <summary>Writes whole b-trees from the leaves up: each level's pages are filled in key order until one page, the root, holds a level.</summary>
/// <param name="pages">Where the pages go.</param>
internal sealed class SqliteTreeWriter(SqlitePageWriter pages)
{
    /// <summary>Writes a table.</summary>
    /// <param name="rows">Each row's rowid and record, in rowid order.</param>
    /// <returns>The root page.</returns>
    public uint WriteTable(IEnumerable<(long RowId, byte[] Record)> rows)
    {
        List<TreeEntry> separators = [];
        SqlitePageCells leaf = new(SqliteFormat.TableLeaf);
        long lastRowId = 0;
        foreach ((long rowId, byte[] record) in rows)
        {
            byte[] cell = TableLeafCell(rowId, record);
            if (!leaf.TryAdd(cell))
            {
                // A table's interior keys repeat the largest rowid to their left.
                separators.Add(new TreeEntry(pages.Append(leaf.ToPage(0)), SqliteVarint.Encode(lastRowId)));
                leaf = new SqlitePageCells(SqliteFormat.TableLeaf);
                leaf.TryAdd(cell);
            }

            lastRowId = rowId;
        }

        uint lastLeaf = pages.Append(leaf.ToPage(0));
        return separators.Count == 0 ? lastLeaf : WriteLevel(SqliteFormat.TableInterior, SqliteFormat.TableInterior, separators, lastLeaf);
    }

    /// <summary>Writes an index. An entry is on a leaf or on an interior page, never both.</summary>
    /// <param name="records">Each entry's record, its key and then its rowid, in the index's order.</param>
    /// <returns>The root page.</returns>
    public uint WriteIndex(IEnumerable<byte[]> records)
    {
        int largestLocal = SqliteFormat.LargestLocalInIndex(SqlitePageWriter.PageSize);
        List<TreeEntry> entries = [.. records.Select(record => new TreeEntry(0, [.. SqliteVarint.Encode(record.Length), .. Spill(record, largestLocal)]))];
        return WriteLevel(SqliteFormat.IndexLeaf, SqliteFormat.IndexInterior, entries, 0);
    }

    /// <summary>The cell of a table's leaf for one row.</summary>
    /// <param name="rowId">The rowid.</param>
    /// <param name="record">The record.</param>
    public byte[] TableLeafCell(long rowId, byte[] record) =>
        [.. SqliteVarint.Encode(record.Length), .. SqliteVarint.Encode(rowId), .. Spill(record, SqliteFormat.LargestLocalInTableLeaf(SqlitePageWriter.PageSize))];

    private byte[] Spill(byte[] payload, int largestLocal)
    {
        int local = SqliteFormat.LocalLength(payload.Length, SqlitePageWriter.PageSize, largestLocal);
        return local == payload.Length ? payload : [.. payload.AsSpan(0, local), .. BigEndian(pages.AppendOverflow(payload.AsSpan(local)))];
    }

    // An entry that does not fit parts its page from the next: it goes up a level, and the child before it, if any, ends the page.
    private uint WriteLevel(byte type, byte typeAbove, IReadOnlyList<TreeEntry> entries, uint rightmostChild)
    {
        bool isLeaf = type == SqliteFormat.IndexLeaf;
        List<TreeEntry> above = [];
        SqlitePageCells page = new(type);
        for (int index = 0; index < entries.Count; index++)
        {
            if (page.TryAdd(CellOf(entries[index], isLeaf)))
            {
                continue;
            }

            // The pages after the parting entry need entries too, one on a leaf and two on an interior page, so near the end an earlier entry parts them.
            int parting = Math.Min(index, entries.Count - (isLeaf ? 2 : 3));
            for (int removed = parting; removed < index; removed++)
            {
                page.RemoveLast();
            }

            above.Add(new TreeEntry(pages.Append(page.ToPage(entries[parting].Child)), entries[parting].Key));
            page = new SqlitePageCells(type);
            index = parting;
        }

        uint last = pages.Append(page.ToPage(rightmostChild));
        return above.Count == 0 ? last : WriteLevel(typeAbove, typeAbove, above, last);
    }

    private static byte[] CellOf(TreeEntry entry, bool isLeaf) => isLeaf ? entry.Key : [.. BigEndian(entry.Child), .. entry.Key];

    private static byte[] BigEndian(uint value)
    {
        byte[] bytes = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(bytes, value);
        return bytes;
    }

    /// <summary>An index entry, or an interior page's child and the key after it.</summary>
    /// <param name="Child">The page left of the key, 0 on a leaf.</param>
    /// <param name="Key">The key as its cell holds it.</param>
    private readonly record struct TreeEntry(uint Child, byte[] Key);
}
