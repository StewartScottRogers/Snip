using System.Buffers.Binary;

namespace Snip.Gdu.Storage.Sqlite;

/// <summary>Reads a database of one table, damaged at a place each row names.</summary>
[TestClass]
public sealed class SqliteDatabaseReaderTests
{
    private const int PageSize = SqlitePageWriter.PageSize;

    [TestMethod]
    [DataRow(new[] { 16, 0x01 }, DisplayName = "a page size below 512")]
    [DataRow(new[] { 16, 0x02, 20, 0xFF }, DisplayName = "too few bytes that are not reserved")]
    [DataRow(new[] { 28, 0x01 }, DisplayName = "more pages than the file has")]
    [DataRow(new[] { 100, 0x02 }, DisplayName = "a schema that is no table")]
    [DataRow(new[] { 103, 0xFF }, DisplayName = "more cells than a page holds")]
    public void Constructor_DamagedPageOne_IsMalformed(int[] offsetsAndValues)
    {
        byte[] file = Database([SqliteRecord.Encode("a")]);
        foreach (int[] change in offsetsAndValues.Chunk(2))
        {
            file[change[0]] = (byte)change[1];
        }

        using MemoryStream stream = new(file);

        Assert.ThrowsExactly<SqliteCorruptException>(() => new SqliteDatabaseReader(stream));
    }

    [TestMethod]
    public void Constructor_PageSizeOf65536_IsRead()
    {
        byte[] file = new byte[65536 * 2];
        SqliteFormat.Magic.CopyTo(file);
        file[17] = 1;
        file[31] = 2;
        file[SqliteFormat.HeaderLength] = SqliteFormat.TableLeaf;
        using MemoryStream stream = new(file);

        Assert.IsEmpty(new SqliteDatabaseReader(stream).TableRoots);
    }

    [TestMethod]
    public void ReadTable_Overflow_ReadsTheWholeRecord()
    {
        string text = new('x', 20000);
        using MemoryStream stream = new(Database([SqliteRecord.Encode(text)]));

        Assert.AreEqual(text, new SqliteDatabaseReader(stream).ReadTable("metadata").Single().Values[0]);
    }

    [TestMethod]
    public void ReadTable_RowIdTwice_IsMalformed()
    {
        using MemoryStream stream = new();
        SqlitePageWriter pages = new(stream);
        long root = new SqliteTreeWriter(pages).WriteTable([(1, SqliteRecord.Encode("a")), (1, SqliteRecord.Encode("b"))]);
        byte[] file = Database([]);
        stream.ToArray().AsSpan((int)(root - 1) * PageSize, PageSize).CopyTo(file.AsSpan(PageOf(file, "metadata")));
        using MemoryStream damaged = new(file);
        SqliteDatabaseReader reader = new(damaged);

        Assert.ThrowsExactly<SqliteCorruptException>(() => reader.ReadTable("metadata").ToList());
    }

    /// <summary>Damage to the one leaf of the table, its cell or its overflow chain.</summary>
    [TestMethod]
    [DataRow("cycle")]
    [DataRow("length")]
    [DataRow("negative length")]
    [DataRow("cell at the end")]
    [DataRow("payload past the page")]
    [DataRow("overflow pointer past the page")]
    public void ReadTable_DamagedPage_IsMalformed(string damage)
    {
        byte[] file = Database([SqliteRecord.Encode(new string('x', 20000))]);
        int page = PageOf(file, "metadata");
        int cell = page + BinaryPrimitives.ReadUInt16BigEndian(file.AsSpan(page + 8));
        switch (damage)
        {
            case "cycle":
                file[page] = SqliteFormat.TableInterior;
                file.AsSpan(page + 3, 2).Clear();
                BinaryPrimitives.WriteUInt32BigEndian(file.AsSpan(page + 8), (uint)(page / PageSize) + 1);
                break;
            case "length":
                new byte[] { 0xFF, 0xFF, 0xFF, 0x7F }.CopyTo(file, cell);
                break;
            case "negative length":
                Enumerable.Repeat((byte)0xFF, 9).ToArray().CopyTo(file, cell);
                break;
            case "cell at the end":
                BinaryPrimitives.WriteUInt16BigEndian(file.AsSpan(page + 8), PageSize);
                break;
            case "payload past the page":
                BinaryPrimitives.WriteUInt16BigEndian(file.AsSpan(page + 8), PageSize - 100);
                new byte[] { 0x81, 0x7F, 0x01 }.CopyTo(file, page + PageSize - 100);
                break;
            default:
                int local = SqliteFormat.LocalLength(20004, PageSize, SqliteFormat.LargestLocalInTableLeaf(PageSize));
                int start = PageSize - local - 5;
                BinaryPrimitives.WriteUInt16BigEndian(file.AsSpan(page + 8), (ushort)start);
                new byte[] { 0x81, 0x9C, 0x24, 0x01 }.CopyTo(file, page + start);
                break;
        }

        using MemoryStream stream = new(file);
        SqliteDatabaseReader reader = new(stream);

        Assert.ThrowsExactly<SqliteCorruptException>(() => reader.ReadTable("metadata").ToList());
    }

    // gdu's empty database with its metadata table replaced by one of these records.
    private static byte[] Database(byte[][] records)
    {
        using MemoryStream stream = new();
        GduSqliteDatabase.Write(stream, null, []);
        SqlitePageWriter pages = new(stream);
        SqliteTreeWriter trees = new(pages);
        SqlitePageCells schema = new(SqliteFormat.TableLeaf, SqliteFormat.HeaderLength);
        long root = trees.WriteTable(records.Select((record, index) => (index + 1L, record)));
        schema.TryAdd(trees.TableLeafCell(1, SqliteRecord.Encode("table", "metadata", "metadata", root, string.Empty)));
        byte[] file = stream.ToArray();
        schema.ToPage(0).AsSpan(SqliteFormat.HeaderLength, PageSize - SqliteFormat.HeaderLength).CopyTo(file.AsSpan(SqliteFormat.HeaderLength));
        BinaryPrimitives.WriteUInt32BigEndian(file.AsSpan(28), (uint)(file.Length / PageSize));
        return file;
    }

    private static int PageOf(byte[] file, string table)
    {
        using MemoryStream stream = new(file);
        return (int)(new SqliteDatabaseReader(stream).TableRoots.Single(root => root.Name == table).RootPage - 1) * PageSize;
    }
}
