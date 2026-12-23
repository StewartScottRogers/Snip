using System.Buffers.Binary;

namespace Snip.Gdu.Storage.Sqlite;

/// <summary>Reads the tables of an SQLite 3 database file. Index b-trees are not read: gdu's rows are ordered again in memory.</summary>
internal sealed class SqliteDatabaseReader
{
    private const uint SchemaRoot = 1;

    private readonly SqlitePageReader _pages;

    /// <summary>Initializes a new instance of the <see cref="SqliteDatabaseReader"/> class and reads the schema.</summary>
    /// <param name="stream">The database, seekable.</param>
    /// <exception cref="SqliteCorruptException">The file is malformed.</exception>
    public SqliteDatabaseReader(Stream stream)
    {
        _pages = new SqlitePageReader(stream);
        TableRoots = [.. ReadTree(SchemaRoot).Select(row => row.Values).Where(values => values is ["table", string, _, long, ..]).Select(values => ((string)values[1]!, (long)values[3]!))];
    }

    /// <summary>Gets each table's name and root page, in the order they were created.</summary>
    public IReadOnlyList<(string Name, long RootPage)> TableRoots { get; }

    /// <summary>Reads a table's rows in rowid order; a table the database does not have has none.</summary>
    /// <param name="name">The table's name.</param>
    /// <returns>Each row's rowid and values.</returns>
    /// <exception cref="SqliteCorruptException">The table is malformed.</exception>
    public IEnumerable<(long RowId, object?[] Values)> ReadTable(string name) =>
        TableRoots.Where(table => table.Name == name).SelectMany(table => ReadTree((uint)table.RootPage));

    // Rowids ascend, so no row can be met twice.
    private IEnumerable<(long RowId, object?[] Values)> ReadTree(uint root)
    {
        long? previous = null;
        foreach ((long RowId, object?[] Values) row in ReadLeaves(root))
        {
            if (row.RowId <= previous)
            {
                throw new SqliteCorruptException();
            }

            previous = row.RowId;
            yield return row;
        }
    }

    private IEnumerable<(long RowId, object?[] Values)> ReadLeaves(uint root)
    {
        Stack<uint> toRead = new([root]);
        while (toRead.TryPop(out uint number))
        {
            byte[] page = _pages.Read(number);
            int header = number == SchemaRoot ? SqliteFormat.HeaderLength : 0;
            if (page[header] == SqliteFormat.TableInterior)
            {
                PushChildren(page, header, toRead);
                continue;
            }

            foreach (int cell in CellOffsets(page, header, page[header] == SqliteFormat.TableLeaf ? 8 : throw new SqliteCorruptException()))
            {
                yield return ReadRow(page, cell);
            }
        }
    }

    // The children in reverse, so the leftmost is read first.
    private static void PushChildren(byte[] page, int header, Stack<uint> toRead)
    {
        toRead.Push(UInt32At(page, header + 8));
        foreach (int cell in CellOffsets(page, header, 12).Reverse())
        {
            toRead.Push(UInt32At(page, cell));
        }
    }

    private static int[] CellOffsets(byte[] page, int header, int headerLength)
    {
        int count = BinaryPrimitives.ReadUInt16BigEndian(page.AsSpan(header + 3));
        int pointers = header + headerLength;
        return pointers + (2 * count) <= page.Length
            ? [.. Enumerable.Range(0, count).Select(index => (int)BinaryPrimitives.ReadUInt16BigEndian(page.AsSpan(pointers + (2 * index))))]
            : throw new SqliteCorruptException();
    }

    private (long RowId, object?[] Values) ReadRow(byte[] page, int cell)
    {
        int offset = cell;
        long length = SqliteVarint.Read(page, ref offset);
        long rowId = SqliteVarint.Read(page, ref offset);
        return (rowId, SqliteRecord.Decode(ReadPayload(page, offset, length)));
    }

    private byte[] ReadPayload(byte[] page, int offset, long length)
    {
        if (length < 0 || length > _pages.Length)
        {
            throw new SqliteCorruptException();
        }

        int local = SqliteFormat.LocalLength(length, _pages.UsableSize, SqliteFormat.LargestLocalInTableLeaf(_pages.UsableSize));
        if (offset + local > page.Length)
        {
            throw new SqliteCorruptException();
        }

        byte[] payload = new byte[length];
        page.AsSpan(offset, local).CopyTo(payload);
        uint next = local < length ? UInt32At(page, offset + local) : 0;
        for (int filled = local; filled < length;)
        {
            byte[] overflow = _pages.Read(next);
            int part = (int)Math.Min(length - filled, overflow.Length - 4);
            overflow.AsSpan(4, part).CopyTo(payload.AsSpan(filled));
            filled += part;
            next = UInt32At(overflow, 0);
        }

        return payload;
    }

    private static uint UInt32At(byte[] page, int offset) =>
        offset + 4 <= page.Length ? BinaryPrimitives.ReadUInt32BigEndian(page.AsSpan(offset)) : throw new SqliteCorruptException();
}
