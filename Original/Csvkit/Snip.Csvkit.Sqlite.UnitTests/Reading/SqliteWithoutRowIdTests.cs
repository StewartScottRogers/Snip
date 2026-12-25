using System.Buffers.Binary;
using System.Text;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Sql;
using Snip.Csvkit.Sql.Storage;
using Snip.Csvkit.Sqlite.Connections;
using Snip.Csvkit.Sqlite.Reading;
using Snip.Csvkit.Sqlite.UnitTests.Writing;
using Snip.Csvkit.Sqlite.Writing;
using static Snip.Csvkit.Sqlite.UnitTests.Reading.DatabaseFiles;

namespace Snip.Csvkit.Sqlite.UnitTests.Reading;

/// <summary>
/// Files that hold WITHOUT ROWID tables (ADR-0364), read and written back. Such a table is an index b-tree whose records begin
/// with the key's columns (<c>fileformat2.html</c> 2.4), so a value put in the wrong place would spoil the user's data without
/// an error. Files with the same schemas and rows were checked with <c>PRAGMA integrity_check</c> of the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqliteWithoutRowIdTests
{
    private const string Path = "/db/x.db";
    private const string Malformed = "database disk image is malformed";
    private const string Simple = "CREATE TABLE t(a, b, PRIMARY KEY(b)) WITHOUT ROWID";

    /// <summary>Each record is given and written as the file has it, and read as the table has it.</summary>
    [TestMethod]
    [DataRow("a, b, c, d, PRIMARY KEY(d, b)", "4|2|1|3", "1|2|3|4", DisplayName = "Keys in another order than the columns")]
    [DataRow("a, b, c, PRIMARY KEY(c, a, b)", "3|1|2", "1|2|3", DisplayName = "A key of all columns")]
    [DataRow("a, b, c, PRIMARY KEY(c, b, c, C, b)", "3|2|1", "1|2|3", DisplayName = "Columns repeated in the key are stored once")]
    [DataRow("a, b, c, PRIMARY KEY(c, a COLLATE NOCASE, a)", "3|1|1|2", "1|2|3", DisplayName = "but once for each collation")]
    [DataRow("a, b, c, PRIMARY KEY(b DESC, c COLLATE NOCASE DESC)", "2|3|1", "1|2|3")]
    [DataRow("a, b INTEGER PRIMARY KEY, c", "2|1|3", "1|2|3")]
    [DataRow("v AS (a+1), a, s AS (a*2) STORED, b, w AS (b), PRIMARY KEY(b)", "4|1|2", "2|1|2|4|4", DisplayName = "Generated columns before and after the key")]
    public void Save_RecordInTheFilesOrder_IsReadInTheTablesAndWrittenBackAsItWas(string columns, string record, string row)
    {
        string sql = $"CREATE TABLE t({columns}) WITHOUT ROWID";
        object?[] values = [.. record.Split('|').Select(value => (object?)long.Parse(value, System.Globalization.CultureInfo.InvariantCulture))];
        MemorySqliteFileStore files = FilesWith(new SqliteFileBuilder().WithoutRowId("t", sql, values).Table("other", "CREATE TABLE other(a)"));
        SqliteDatabaseFile database = Open(files);
        database.Session.Execute("INSERT INTO other VALUES (2)");
        database.Session.Commit();

        database.Save();
        SqliteDatabase saved = Read(files.Files[Path]);

        CollectionAssert.AreEqual(new[] { Integers(record) }, IndexTreeWalker.EntriesOf(files.Files[Path], "t"));
        CollectionAssert.AreEqual(new[] { Integers(row) }, Query(saved, "SELECT * FROM t"));
        CollectionAssert.AreEqual(new[] { $"text:{sql}" }, Query(saved, "SELECT sql FROM sqlite_schema WHERE name = 't'"));
    }

    /// <summary>
    /// Such a table has no rowids. Of two rows with one key of another UNIQUE constraint, the later in the table's order is taken,
    /// which is Snip's own choice: SQLite's depends on its index pages (ADR-0172).
    /// </summary>
    [TestMethod]
    [DataRow("INSERT OR REPLACE INTO t VALUES(5, 1)", "integer:2|integer:1", "integer:5|integer:1")]
    [DataRow("INSERT INTO t VALUES(5, 1) ON CONFLICT(u) DO UPDATE SET u = 7", "integer:2|integer:1", "integer:9|integer:7")]
    public void Save_AfterOneOfTwoRowsOfAKeyIsTaken_KeepsTheOther(string sql, params string[] expected)
    {
        MemorySqliteFileStore files = FilesWith(new SqliteFileBuilder().WithoutRowId("t", "CREATE TABLE t(k PRIMARY KEY, u UNIQUE) WITHOUT ROWID", [2L, 1L], [9L, 1L]));
        SqliteDatabaseFile database = Open(files);
        database.Session.Execute(sql);
        database.Session.Commit();

        database.Save();

        CollectionAssert.AreEqual(expected, Query(Read(files.Files[Path]), "SELECT * FROM t"));
    }

    /// <summary>
    /// Observed with SQLite 3.53.4: an UPDATE that sets no column of the shared key u nor of the PRIMARY KEY is not held to u; one
    /// that sets either is, whether or not the value differs.
    /// </summary>
    [TestMethod]
    [DataRow("UPDATE OR REPLACE t SET b = 7 WHERE k = 9", "integer:2|integer:1|integer:5", "integer:9|integer:1|integer:7")]
    [DataRow("UPDATE t SET b = 7 WHERE k = 2", "integer:2|integer:1|integer:7", "integer:9|integer:1|integer:6")]
    [DataRow("INSERT INTO t VALUES(4, 1, 7) ON CONFLICT(u) DO UPDATE SET b = excluded.b", "integer:2|integer:1|integer:5", "integer:9|integer:1|integer:7")]
    [DataRow("UPDATE OR IGNORE t SET k = 8 WHERE k = 9", "integer:2|integer:1|integer:5", "integer:9|integer:1|integer:6")]
    [DataRow("UPDATE OR REPLACE t SET k = k WHERE k = 9", "integer:9|integer:1|integer:6")]
    [DataRow("UPDATE OR REPLACE t SET u = 1 WHERE k = 9", "integer:9|integer:1|integer:6")]
    public void Save_AfterAnUpdateOfOneOfTwoRowsOfAKey_KeepsTheOtherUnlessTheKeyIsSet(string sql, params string[] expected)
    {
        MemorySqliteFileStore files = FilesWith(new SqliteFileBuilder().WithoutRowId("t", "CREATE TABLE t(k PRIMARY KEY, u UNIQUE, b) WITHOUT ROWID", [2L, 1L, 5L], [9L, 1L, 6L]));
        SqliteDatabaseFile database = Open(files);
        database.Session.Execute(sql);
        database.Session.Commit();

        database.Save();

        CollectionAssert.AreEqual(expected, Query(Read(files.Files[Path]), "SELECT * FROM t"));
    }
    /// <summary>
    /// 2.5.1: an entry ends with what its terms leave out of the key. Observed: a DESC term of the key is backwards there in an
    /// index CREATE INDEX made, and forwards in a constraint's.
    /// </summary>
    [TestMethod]
    [DataRow("CREATE INDEX i ON t(v)", "i", "integer:5|integer:2|text:a", "integer:5|integer:1|text:b", "integer:5|integer:1|text:a")]
    [DataRow("CREATE INDEX i ON t(v, w)", "i", "integer:5|text:a|integer:2", "integer:5|text:a|integer:1", "integer:5|text:b|integer:1")]
    [DataRow("CREATE INDEX i ON t(w COLLATE BINARY DESC)", "i", "text:b|integer:1|text:b", "text:a|integer:2|text:a", "text:a|integer:1|text:a")]
    [DataRow("CREATE INDEX i ON t(w, k) WHERE k = 1", "i", "text:a|integer:1", "text:b|integer:1")]
    [DataRow("", "sqlite_autoindex_t_1", "null|integer:1|text:a", "null|integer:1|text:b", "null|integer:2|text:a")]
    public void Save_SecondaryIndex_EndsInTheKeysOtherColumns(string createIndex, string index, params string[] expected)
    {
        MemorySqliteFileStore files = new();
        SqliteDatabaseFile database = Open(files);
        database.Session.Execute("CREATE TABLE t(u UNIQUE, v, w COLLATE NOCASE, k, PRIMARY KEY(k DESC, w DESC)) WITHOUT ROWID");
        database.Session.Execute("INSERT INTO t VALUES(NULL, 5, 'a', 1), (NULL, 5, 'b', 1), (NULL, 5, 'a', 2)");
        database.Session.Execute(createIndex);
        database.Session.Commit();

        database.Save();

        CollectionAssert.AreEqual(expected, IndexTreeWalker.EntriesOf(files.Files[Path], index));
        CollectionAssert.AreEqual(
            new[] { "integer:2|text:a|null|integer:5", "integer:1|text:b|null|integer:5", "integer:1|text:a|null|integer:5" },
            IndexTreeWalker.EntriesOf(files.Files[Path], "t"));
    }

    /// <summary>Rows sit on interior pages too, and an index page keeps less of a row than a table's leaf does (1.6).</summary>
    [TestMethod]
    [DataRow(512, 1u)]
    [DataRow(1024, 2u)]
    [DataRow(4096, 3u)]
    public void Save_ManyRowsWithOverflow_LosesNone(int pageSize, uint textEncoding)
    {
        SqliteFileBuilder builder = new(pageSize, 0, textEncoding);
        MemorySqliteFileStore files = FilesWith(builder.WithoutRowId("t", "CREATE TABLE t(a TEXT, b INTEGER, c, PRIMARY KEY(c DESC, a)) WITHOUT ROWID"));
        SqliteDatabaseFile database = Open(files);
        database.Session.InsertRows(new(null, "t"), ["a", "b", "c"], [.. Enumerable.Range(0, 1500).Select(row => (SqlValue[])
        [
            SqlValue.FromText((char)('\u0100' + (row % 300)) + new string('x', row * 37 % 900)),
            SqlValue.FromInteger(row),
            SqlValue.FromInteger(row % 7),
        ])]);
        database.Session.Commit();
        string[] rows = [.. database.Session.Execute("SELECT * FROM t").Rows.Select(row => string.Join('|', row.Select(Show)))];

        database.Save();
        SqliteDatabase saved = Read(files.Files[Path]);

        Assert.HasCount(1500, rows);
        CollectionAssert.AreEqual(rows, Query(saved, "SELECT * FROM t"));
        CollectionAssert.AllItemsAreUnique(rows);
        Encoding text = textEncoding switch { 2 => Encoding.Unicode, 3 => Encoding.BigEndianUnicode, _ => Encoding.UTF8 };
        Assert.HasCount(1500, IndexTreeWalker.EntriesOf(files.Files[Path], "t", pageSize, text));
    }

    [TestMethod]
    public void Read_InteriorPages_ReadsTheirRowsBetweenTheirChildrens()
    {
        SqliteFileBuilder builder = new(512);
        string large = new('L', 3000);
        int[] leaves = [.. new[] { "a", "c", "e", "g" }.Select(key => builder.AddIndexLeaf(builder.Record(key, 1L)))];
        int left = builder.AddIndexInterior(leaves[1], (leaves[0], builder.Record("b", large)));
        int right = builder.AddIndexInterior(leaves[3], (leaves[2], builder.Record("f", 1L)));
        int root = builder.AddIndexInterior(right, (left, builder.Record("d", 1L)));
        byte[] file = builder.Schema("table", "t", "t", (long)root, Simple).Build();

        SqliteDatabase database = Read(file);

        CollectionAssert.AreEqual(new[] { "text:a", "text:b", "text:c", "text:d", "text:e", "text:f", "text:g" }, Query(database, "SELECT b FROM t"));
        CollectionAssert.AreEqual(new[] { $"text:{large}" }, Query(database, "SELECT a FROM t WHERE b = 'b'"));
    }

    [TestMethod]
    public void Save_EmptyTable_StaysEmptyAndTakesRows()
    {
        MemorySqliteFileStore files = FilesWith(new SqliteFileBuilder().WithoutRowId("t", Simple));
        SqliteDatabaseFile database = Open(files);
        database.Session.Execute("CREATE TABLE u(k PRIMARY KEY) WITHOUT ROWID");
        database.Session.Commit();
        database.Save();
        database = Open(files);
        database.Session.Execute("INSERT INTO u VALUES (1)");
        database.Session.Commit();

        database.Save();

        Assert.IsEmpty(IndexTreeWalker.EntriesOf(files.Files[Path], "t"));
        CollectionAssert.AreEqual(new[] { "integer:1" }, IndexTreeWalker.EntriesOf(files.Files[Path], "u"));
    }

    /// <summary>A record of one empty value is 3 bytes with its length, and integrity_check wants 4 for each cell (observed).</summary>
    [TestMethod]
    public void Save_ShortestRecords_TakeFourBytesEach()
    {
        MemorySqliteFileStore files = new();
        SqliteDatabaseFile database = Open(files);
        database.Session.Execute("CREATE TABLE t(k PRIMARY KEY) WITHOUT ROWID");
        database.Session.Execute("INSERT INTO t VALUES (0), (1), (''), (x'')");
        database.Session.Commit();

        database.Save();

        ReadOnlySpan<byte> page = files.Files[Path].AsSpan(4096, 4096);
        Assert.AreEqual(4096 - 16, BinaryPrimitives.ReadUInt16BigEndian(page[5..]));
        CollectionAssert.AreEqual(new[] { "integer:0", "integer:1", "text:", "blob:" }, Query(Read(files.Files[Path]), "SELECT * FROM t"));
    }

    /// <summary>2.1: a row written before ALTER TABLE ADD COLUMN has no value for the column.</summary>
    [TestMethod]
    public void Read_RecordsShorterThanTheTable_TakeTheDefaults()
    {
        SqliteDatabase database = Read(new SqliteFileBuilder()
            .WithoutRowId("t", "CREATE TABLE t(a, b PRIMARY KEY, c DEFAULT 'd', v AS (c||b), e) WITHOUT ROWID", [1L], [2L, 5L], [3L, 6L, 7L, 8L, 9L])
            .Build());

        CollectionAssert.AreEqual(
            new[] { "null|integer:1|text:d|text:d1|null", "integer:5|integer:2|text:d|text:d2|null", "integer:6|integer:3|integer:7|text:73|integer:8" },
            Query(database, "SELECT * FROM t"));
    }

    [TestMethod]
    [DataRow("INSERT INTO t VALUES (9, 1)")]
    [DataRow("INSERT INTO t VALUES (9, NULL)")]
    [DataRow("INSERT INTO t(a) VALUES (9)")]
    [DataRow("INSERT INTO t VALUES (8, 8), (9, 1)")]
    [DataRow("UPDATE t SET b = b + 1")]
    [DataRow("UPDATE t SET b = NULL")]
    [DataRow("UPDATE t SET rowid = 1")]
    [DataRow("INSERT INTO t VALUES (9, 1) ON CONFLICT(b) DO UPDATE SET b = 2")]
    [DataRow("DELETE FROM t WHERE rowid = 1")]
    [DataRow("CREATE UNIQUE INDEX i ON t(a)")]
    [DataRow("DROP INDEX sqlite_autoindex_t_1")]
    [DataRow("CREATE TABLE u(a) WITHOUT ROWID")]
    [DataRow("CREATE TABLE u(a INTEGER PRIMARY KEY AUTOINCREMENT) WITHOUT ROWID")]
    public void Close_AfterAStatementThatIsRefused_LeavesTheFileByteForByte(string sql)
    {
        MemorySqliteFileStore files = FilesWith(new SqliteFileBuilder().WithoutRowId("t", Simple, [1L, 5L], [2L, 5L]).Table("other", "CREATE TABLE other(a)"));
        byte[] original = [.. files.Files[Path]];
        DatabaseConnection connection = DatabaseConnection.Open("sqlite:///x.db", [], TimeProvider.System, files);
        using StringWriter standardError = new();

        Assert.ThrowsExactly<PythonException>(() => connection.UseThenClose(
            () =>
            {
                connection.Execute("INSERT INTO other VALUES (2)");
                connection.Execute(sql);
            },
            standardError));

        CollectionAssert.AreEqual(original, files.Files[Path]);
        Assert.IsEmpty(files.Changes);
    }

    [TestMethod]
    [DataRow("INSERT INTO t VALUES (3, 3)", "integer:1|integer:5", "integer:2|integer:5", "integer:3|integer:3")]
    [DataRow("UPDATE t SET b = 9 WHERE b = 1", "integer:2|integer:5", "integer:9|integer:5")]
    [DataRow("DELETE FROM t WHERE b = 1", "integer:2|integer:5")]
    public void Close_AfterAChangeToTheTableAlone_SavesIt(string sql, params string[] expected)
    {
        MemorySqliteFileStore files = FilesWith(new SqliteFileBuilder().WithoutRowId("t", Simple, [1L, 5L], [2L, 5L]));
        DatabaseConnection connection = DatabaseConnection.Open("sqlite:///x.db", [], TimeProvider.System, files);
        using StringWriter standardError = new();

        connection.UseThenClose(
            () =>
            {
                connection.Execute(sql);
                connection.Session.Commit();
            },
            standardError);

        CollectionAssert.AreEqual(expected, IndexTreeWalker.EntriesOf(files.Files[Path], "t"));
    }

    [TestMethod]
    [DataRow("a, b, PRIMARY KEY(b)", "2;1", DisplayName = "Keys out of order")]
    [DataRow("a, b, PRIMARY KEY(b)", "1;1", DisplayName = "A key twice")]
    [DataRow("a, b, PRIMARY KEY(b DESC)", "1;2", DisplayName = "Keys forwards in a DESC key")]
    [DataRow("a, b, PRIMARY KEY(b, a)", "1", DisplayName = "A record without all of the key")]
    public void Open_RecordsThatCannotBeTheTables_AreMalformedAndNothingIsWritten(string columns, string records)
    {
        SqliteFileBuilder builder = new();
        builder.WithoutRowId("t", $"CREATE TABLE t({columns}) WITHOUT ROWID", [.. records.Split(';').Select(key => (object?[])[(long)(key[0] - '0')])]);

        AssertRefused(builder, Malformed);
    }

    /// <summary>What the file holds is no key of the table's: 1 and '1' are one key in an INTEGER column.</summary>
    [TestMethod]
    [DataRow("a INTEGER PRIMARY KEY", "two rows have the same PRIMARY KEY", 1L, "1")]
    [DataRow("a PRIMARY KEY", "NULL value in t.a", null, 1L)]
    public void Open_KeysTheTableCannotHold_AreRefusedAndNothingIsWritten(string columns, string reason, object? first, object? second)
    {
        SqliteFileBuilder builder = new();
        builder.WithoutRowId("t", $"CREATE TABLE t({columns}) WITHOUT ROWID", [first], [second]);

        AssertRefused(builder, $"cannot load table t: {reason}");
    }

    [TestMethod]
    public void Open_OneColumnWithTwoValues_IsRefusedAndNothingIsWritten()
    {
        SqliteFileBuilder builder = new();
        builder.WithoutRowId("t", "CREATE TABLE t(a, PRIMARY KEY(a COLLATE NOCASE, a)) WITHOUT ROWID", ["x", "X"]);

        AssertRefused(builder, "cannot load table t: a record has two values for one column");
    }

    [TestMethod]
    public void Open_OrdinaryTablesPagesUnderAWithoutRowIdSchema_AreMalformedAndNothingIsWritten() =>
        AssertRefused(new SqliteFileBuilder().Table("t", Simple, [1L, 2L]), Malformed);

    [TestMethod]
    public void Open_WithoutRowIdPagesUnderAnOrdinarySchema_AreMalformedAndNothingIsWritten() =>
        AssertRefused(new SqliteFileBuilder().WithoutRowId("t", "CREATE TABLE t(a, b, PRIMARY KEY(b))", [1L, 2L]), Malformed);

    [TestMethod]
    [DataRow(2, DisplayName = "Itself")]
    [DataRow(3, DisplayName = "Another table's root")]
    [DataRow(99, DisplayName = "No page")]
    public void Open_InteriorPageWhoseChildIsNotItsOwn_IsMalformedAndNothingIsWritten(int child)
    {
        SqliteFileBuilder builder = new();
        int root = builder.AddIndexInterior(child, (4, builder.Record("m", 1L)));
        int other = builder.AddIndexLeaf(builder.Record("z", 1L));
        builder.AddIndexLeaf(builder.Record("a", 1L));
        builder.Schema("table", "t", "t", (long)root, Simple).Schema("table", "u", "u", (long)other, "CREATE TABLE u(a, b, PRIMARY KEY(b)) WITHOUT ROWID");

        AssertRefused(builder, Malformed);
    }

    /// <summary>An index's entries look like the rows of a table with such a key, so no page may be an index's and a table's.</summary>
    [TestMethod]
    public void Open_TableWhoseRootIsAnIndexs_IsMalformedAndNothingIsWritten()
    {
        SqliteFileBuilder builder = new();
        int entries = builder.AddIndexLeaf(builder.Record(5L, 1L), builder.Record(6L, 2L));
        builder.Schema("table", "t", "t", (long)entries, Simple).Table("u", "CREATE TABLE u(a)", [5L], [6L]).Schema("index", "i", "u", (long)entries, "CREATE INDEX i ON u(a)");

        AssertRefused(builder, Malformed);
    }

    [TestMethod]
    public void Read_IndexWithItsOwnPages_IsRead()
    {
        SqliteFileBuilder builder = new();
        builder.WithoutRowId("t", Simple, [1L, 5L]);
        int entries = builder.AddIndexLeaf(builder.Record(5L, 1L));

        SqliteDatabase database = Read(builder.Schema("index", "i", "t", (long)entries, "CREATE UNIQUE INDEX i ON t(a)").Build());

        Assert.AreEqual("UNIQUE constraint failed: t.a", Assert.ThrowsExactly<SqlException>(() => database.Session.Execute("INSERT INTO t VALUES (5, 2)")).Message);
    }

    /// <summary>
    /// Whatever one byte of the table's pages is changed to, the file is read or refused, and nothing else happens. The unused
    /// bytes between a page's cell pointers and its cells are left out.
    /// </summary>
    [TestMethod]
    public void Read_AnyByteOfTheTablesPagesChanged_IsReadOrRefused()
    {
        SqliteFileBuilder builder = new(512);
        int left = builder.AddIndexLeaf(builder.Record("a", new string('v', 150)), builder.Record("b", 1L));
        int right = builder.AddIndexLeaf(builder.Record("d", 1L));
        int root = builder.AddIndexInterior(right, (left, builder.Record("c", 1L)));
        byte[] file = builder.Schema("table", "t", "t", (long)root, Simple).Build();
        int refused = 0;

        foreach (int offset in Enumerable.Range(512, file.Length - 512).Where(offset => offset % 512 < 20 || file[offset] != 0))
        {
            foreach (byte change in new byte[] { 0x01, 0x80, 0xFF })
            {
                try
                {
                    Read(Patch(file, offset, (byte)(file[offset] ^ change)));
                }
                catch (SqlException)
                {
                    refused++;
                }
            }
        }

        Assert.IsGreaterThan(100, refused);
    }

    private static MemorySqliteFileStore FilesWith(SqliteFileBuilder builder) => new() { Files = { [Path] = builder.Build() } };

    private static SqliteDatabaseFile Open(MemorySqliteFileStore files) => SqliteDatabaseFile.Open("x.db", TimeProvider.System, files);

    private static void AssertRefused(SqliteFileBuilder builder, string message)
    {
        MemorySqliteFileStore files = FilesWith(builder);
        byte[] original = [.. files.Files[Path]];

        SqlException error = Assert.ThrowsExactly<SqlException>(() => Open(files));

        Assert.AreEqual(message, error.Message);
        CollectionAssert.AreEqual(original, files.Files[Path]);
        Assert.IsEmpty(files.Changes);
    }

    private static string Integers(string values) => string.Join('|', values.Split('|').Select(value => $"integer:{value}"));
}
