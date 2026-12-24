using System.Buffers.Binary;
using System.Text;

namespace Snip.Csvkit.Sqlite.UnitTests.Reading;

/// <summary>
/// Builds a SQLite database file byte by byte as fileformat2.html describes it: records (2.1), b-tree pages (1.6),
/// overflow chains (1.7), the schema table on page 1 (2.6) and the database header (1.3). It shares no code with the
/// reader. Pages are numbered in the order they are added, from 2.
/// </summary>
internal sealed class SqliteFileBuilder(int pageSize = 4096, int reservedBytes = 0, uint textEncoding = 1)
{
    private readonly List<byte[]> pages = [new byte[pageSize]];
    private readonly List<(long RowId, byte[] Record)> schema = [];

    private int UsableSize => pageSize - reservedBytes;

    private Encoding Text => textEncoding switch
    {
        2 => Encoding.Unicode,
        3 => Encoding.BigEndianUnicode,
        _ => Encoding.UTF8,
    };

    /// <summary>The varint of a value (1.6).</summary>
    internal static byte[] Varint(long value)
    {
        ulong bits = (ulong)value;
        if (bits >> 56 != 0)
        {
            return NineBytes(bits);
        }

        List<byte> bytes = [(byte)(bits & 0x7F)];
        for (bits >>= 7; bits != 0; bits >>= 7)
        {
            bytes.Insert(0, (byte)(0x80 | (bits & 0x7F)));
        }

        return [.. bytes];
    }

    /// <summary>A record of values with the serial types given (2.1).</summary>
    internal static byte[] RawRecord(params (long SerialType, byte[] Content)[] values)
    {
        byte[] types = [.. values.SelectMany(value => Varint(value.SerialType))];
        int headerLength = types.Length + 1;
        byte[] header = headerLength < 128 ? Varint(headerLength) : Varint(headerLength + 1);
        return [.. header, .. types, .. values.SelectMany(value => value.Content)];
    }

    /// <summary>A record of null, long, double, string and byte[] values.</summary>
    internal byte[] Record(params object?[] values) => RawRecord([.. values.Select(Encode)]);

    /// <summary>Adds a leaf page of rows, and the overflow pages its records need; returns its number.</summary>
    internal int AddLeaf(params (long RowId, byte[] Record)[] rows)
    {
        byte[][] cells = [.. rows.Select(row => LeafCell(row.RowId, row.Record))];
        return AddPage(TreePage(new byte[pageSize], 0, 0x0D, cells, null));
    }

    /// <summary>Adds an interior page: children with their largest rowids, then the right-most child.</summary>
    internal int AddInterior(int rightmost, params (int Child, long Key)[] children) =>
        AddPage(TreePage(new byte[pageSize], 0, 0x05, [.. children.Select(child => (byte[])[.. BigEndian((uint)child.Child), .. Varint(child.Key)])], (uint)rightmost));

    /// <summary>Adds a leaf page of an index b-tree, and the overflow pages its records need; returns its number.</summary>
    internal int AddIndexLeaf(params byte[][] records) =>
        AddPage(TreePage(new byte[pageSize], 0, 0x0A, [.. records.Select(record => Payload([.. Varint(record.Length)], record, LargestInIndex))], null));

    /// <summary>Adds an interior page of an index b-tree: children, each with the record after it, then the right-most child.</summary>
    internal int AddIndexInterior(int rightmost, params (int Child, byte[] Record)[] children) =>
        AddPage(TreePage(
            new byte[pageSize],
            0,
            0x02,
            [.. children.Select(child => Payload([.. BigEndian((uint)child.Child), .. Varint(child.Record.Length)], child.Record, LargestInIndex))],
            (uint)rightmost));

    /// <summary>Adds a page as it stands; returns its number.</summary>
    internal int AddPage(byte[] page)
    {
        pages.Add(page);
        return pages.Count;
    }

    /// <summary>Adds a schema row.</summary>
    internal SqliteFileBuilder Schema(object? type, object? name, object? table, object? rootPage, object? sql) =>
        SchemaRecord(Record(type, name, table, rootPage, sql));

    /// <summary>Adds a schema row as an encoded record.</summary>
    internal SqliteFileBuilder SchemaRecord(byte[] record)
    {
        schema.Add((schema.Count + 1, record));
        return this;
    }

    /// <summary>Adds a table of rows with rowids 1, 2, ... on one leaf.</summary>
    internal SqliteFileBuilder Table(string name, string sql, params object?[][] rows) =>
        Schema("table", name, name, (long)AddLeaf([.. rows.Select((row, index) => (index + 1L, Record(row)))]), sql);

    /// <summary>Adds a WITHOUT ROWID table on one leaf, its records given as they are stored: the key's columns first (2.4).</summary>
    internal SqliteFileBuilder WithoutRowId(string name, string sql, params object?[][] records) =>
        Schema("table", name, name, (long)AddIndexLeaf([.. records.Select(record => Record(record))]), sql);

    /// <summary>The whole file.</summary>
    internal byte[] Build()
    {
        byte[][] cells = [.. schema.Select(row => LeafCell(row.RowId, row.Record))];
        TreePage(pages[0], 100, 0x0D, cells, null);
        WriteHeader(pages[0]);
        return [.. pages.SelectMany(page => page)];
    }

    private static byte[] NineBytes(ulong bits)
    {
        byte[] bytes = new byte[9];
        bytes[8] = (byte)bits;
        ulong rest = bits >> 8;
        for (int index = 7; index >= 0; index--, rest >>= 7)
        {
            bytes[index] = (byte)(0x80 | (rest & 0x7F));
        }

        return bytes;
    }

    private static byte[] BigEndian(uint value)
    {
        byte[] bytes = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(bytes, value);
        return bytes;
    }

    private (long SerialType, byte[] Content) Encode(object? value)
    {
        switch (value)
        {
            case null:
                return (0, []);
            case long integer:
                byte[] wide = new byte[8];
                BinaryPrimitives.WriteInt64BigEndian(wide, integer);
                return (6, wide);
            case double real:
                byte[] bits = new byte[8];
                BinaryPrimitives.WriteDoubleBigEndian(bits, real);
                return (7, bits);
            case string text:
                byte[] characters = Text.GetBytes(text);
                return ((2 * characters.Length) + 13, characters);
            default:
                byte[] blob = (byte[])value;
                return ((2 * blob.Length) + 12, blob);
        }
    }

    // 1.6: X, the most a cell keeps, is U-35 for a table's leaf and ((U-12)*64/255)-23 for an index's pages.
    private int LargestInIndex => ((UsableSize - 12) * 64 / 255) - 23;

    private byte[] LeafCell(long rowId, byte[] record) => Payload([.. Varint(record.Length), .. Varint(rowId)], record, UsableSize - 35);

    // 1.6: a payload longer than X keeps K = M+((P-M)%(U-4)) bytes on the page if K <= X, else M = ((U-12)*32/255)-23.
    private byte[] Payload(byte[] before, byte[] record, int largest)
    {
        int smallest = ((UsableSize - 12) * 32 / 255) - 23;
        int filling = smallest + ((record.Length - smallest) % (UsableSize - 4));
        int local = record.Length <= largest ? record.Length : filling <= largest ? filling : smallest;
        byte[] start = [.. before, .. record[..local]];
        return local == record.Length ? start : [.. start, .. BigEndian(AddOverflow(record[local..]))];
    }

    // 1.7: each overflow page is the next page's number, 0 on the last, then content.
    private uint AddOverflow(byte[] rest)
    {
        byte[][] chunks = [.. rest.Chunk(UsableSize - 4)];
        uint first = (uint)pages.Count + 1;
        for (int index = 0; index < chunks.Length; index++)
        {
            byte[] page = new byte[pageSize];
            uint next = index == chunks.Length - 1 ? 0 : first + (uint)index + 1;
            BinaryPrimitives.WriteUInt32BigEndian(page, next);
            chunks[index].CopyTo(page, 4);
            AddPage(page);
        }

        return first;
    }

    private byte[] TreePage(byte[] page, int start, byte type, byte[][] cells, uint? rightmost)
    {
        page[start] = type;
        BinaryPrimitives.WriteUInt16BigEndian(page.AsSpan(start + 3), (ushort)cells.Length);
        int pointer = start + 8;
        if (rightmost is uint child)
        {
            BinaryPrimitives.WriteUInt32BigEndian(page.AsSpan(pointer), child);
            pointer += 4;
        }

        int content = UsableSize;
        foreach (byte[] cell in cells)
        {
            content -= cell.Length;
            Assert.IsGreaterThanOrEqualTo(pointer + 2, content, "The test's rows do not fit the page.");
            cell.CopyTo(page, content);
            BinaryPrimitives.WriteUInt16BigEndian(page.AsSpan(pointer), (ushort)content);
            pointer += 2;
        }

        BinaryPrimitives.WriteUInt16BigEndian(page.AsSpan(start + 5), (ushort)content);
        return page;
    }

    private void WriteHeader(byte[] page)
    {
        "SQLite format 3\0"u8.CopyTo(page);
        BinaryPrimitives.WriteUInt16BigEndian(page.AsSpan(16), (ushort)(pageSize == 65536 ? 1 : pageSize));
        page[18] = 1;
        page[19] = 1;
        page[20] = (byte)reservedBytes;
        page[21] = 64;
        page[22] = 32;
        page[23] = 32;
        BinaryPrimitives.WriteUInt32BigEndian(page.AsSpan(24), 7);
        BinaryPrimitives.WriteUInt32BigEndian(page.AsSpan(28), (uint)pages.Count);
        BinaryPrimitives.WriteUInt32BigEndian(page.AsSpan(44), 4);
        BinaryPrimitives.WriteUInt32BigEndian(page.AsSpan(56), textEncoding);
        BinaryPrimitives.WriteUInt32BigEndian(page.AsSpan(92), 7);
    }
}
