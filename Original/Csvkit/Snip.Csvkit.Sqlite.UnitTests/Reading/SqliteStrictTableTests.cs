using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Sql;
using Snip.Csvkit.Sqlite.Connections;
using Snip.Csvkit.Sqlite.Reading;
using Snip.Csvkit.Sqlite.UnitTests.Writing;
using Snip.Csvkit.Sqlite.Writing;
using static Snip.Csvkit.Sqlite.UnitTests.Reading.DatabaseFiles;

namespace Snip.Csvkit.Sqlite.UnitTests.Reading;

/// <summary>
/// Files that hold STRICT tables (sqlite.org <c>stricttables.html</c>), read and written back. The file is the user's data
/// and is untrusted: a value that is not of its column's type is refused, never converted (ADR-0351).
/// </summary>
[TestClass]
public sealed class SqliteStrictTableTests
{
    private const string Path = "/db/x.db";

    private const string EveryType = "CREATE TABLE s(id INTEGER PRIMARY KEY, i INT, r REAL, t TEXT, b BLOB, a ANY) STRICT";

    private static readonly string[] EveryTypesRows =
    [
        "integer:1|integer:5|real:5|text:5|blob:35|text:5",
        "integer:2|integer:-9223372036854775808|real:0.1|text:|blob:|integer:5",
        "integer:3|null|null|null|null|real:5",
        "integer:4|integer:0|real:-3|text:0x|blob:00FF|blob:35",
    ];

    // fileformat2.html 2.1: SQLite stores a REAL column's whole number as an integer, and gives it back as a REAL.
    [TestMethod]
    public void Read_EveryType_GivesEachValueAsItIs()
    {
        SqliteDatabase database = Read(FileWithEveryType(1));

        CollectionAssert.AreEqual(EveryTypesRows, Query(database, "SELECT * FROM s"));
        Assert.AreEqual("cannot store TEXT value in INT column s.i", FailureOf(database, "INSERT INTO s(i) VALUES('x')"));
        Assert.IsEmpty(database.NotLoaded);
    }

    [TestMethod]
    [DataRow(1u)]
    [DataRow(2u)]
    public void Save_FileWithAStrictTable_LosesAndConvertsNothing(uint textEncoding)
    {
        MemorySqliteFileStore files = new() { Files = { [Path] = FileWithEveryType(textEncoding) } };
        SqliteDatabaseFile database = SqliteDatabaseFile.Open("x.db", TimeProvider.System, files);
        database.Session.Execute("INSERT INTO other VALUES (2)");
        database.Session.Execute("CREATE TABLE made(q ANY PRIMARY KEY) STRICT");
        database.Session.Execute("INSERT INTO made VALUES ('07')");
        database.Session.Commit();

        database.Save();
        SqliteDatabase saved = Read(files.Files[Path]);

        CollectionAssert.AreEqual(EveryTypesRows, Query(saved, "SELECT * FROM s"));
        CollectionAssert.AreEqual(new[] { "text:07" }, Query(saved, "SELECT q FROM made"));
        CollectionAssert.AreEqual(
            new[] { $"text:{EveryType}", "text:CREATE TABLE other(a)", "text:CREATE TABLE made(q ANY PRIMARY KEY) STRICT", "null" },
            Query(saved, "SELECT sql FROM sqlite_schema"));
        Assert.AreEqual("cannot store REAL value in INT column s.i", FailureOf(saved, "UPDATE s SET i = 1.5"));
        Assert.AreEqual("NOT NULL constraint failed: made.q", FailureOf(saved, "INSERT INTO made VALUES(NULL)"));
    }

    [TestMethod]
    [DataRow("INSERT INTO s(i) VALUES(1), ('x')")]
    [DataRow("INSERT OR REPLACE INTO s(id, i) VALUES(1, 'x')")]
    [DataRow("UPDATE s SET b = 1")]
    [DataRow("INSERT INTO s(t) SELECT x'00'")]
    public void Close_AfterAStatementARowsTypeRefused_LeavesTheFileByteForByte(string sql)
    {
        byte[] file = FileWithEveryType(1);
        byte[] original = [.. file];
        MemorySqliteFileStore files = new() { Files = { [Path] = file } };
        DatabaseConnection connection = DatabaseConnection.Open("sqlite:///x.db", [], TimeProvider.System, files);
        using StringWriter standardError = new();

        PythonException error = Assert.ThrowsExactly<PythonException>(() => connection.UseThenClose(
            () =>
            {
                connection.Execute("INSERT INTO other VALUES (2)");
                connection.Execute(sql);
            },
            standardError));

        Assert.StartsWith("(sqlite3.IntegrityError) cannot store ", error.Message);
        CollectionAssert.AreEqual(original, files.Files[Path]);
        Assert.IsEmpty(files.Changes);
    }

    // Observed, with the text changed through PRAGMA writable_schema: SQLite reads such rows, and its PRAGMA
    // integrity_check says what is said here. Applying the column's affinity would have made the first two 12 and 1.
    [TestMethod]
    [DataRow("a INT", "12", "non-INT value in t.a")]
    [DataRow("a INTEGER", 1.0, "non-INTEGER value in t.a")]
    [DataRow("a INT", "x", "non-INT value in t.a")]
    [DataRow("a REAL", "3", "non-REAL value in t.a")]
    [DataRow("a TEXT", 5L, "non-TEXT value in t.a")]
    [DataRow("a TEXT", new byte[] { 0 }, "non-TEXT value in t.a")]
    [DataRow("a BLOB", "x", "non-BLOB value in t.a")]
    [DataRow("a BLOB", 5L, "non-BLOB value in t.a")]
    public void Read_ValueOfAnotherType_IsRefused(string column, object value, string expected)
    {
        byte[] file = new SqliteFileBuilder().Table("t", $"CREATE TABLE t({column}) STRICT", [null], [value]).Build();

        Assert.AreEqual($"cannot load table t: {expected}", ErrorOf(file));
    }

    /// <summary>A record without a column's value takes the DEFAULT, whose type SQLite checks when ALTER TABLE adds the column.</summary>
    [TestMethod]
    [DataRow("z INT DEFAULT '5'", "integer:5")]
    [DataRow("z REAL DEFAULT 5", "real:5")]
    [DataRow("z ANY DEFAULT '5'", "text:5")]
    [DataRow("z INT NOT NULL", "null")]
    public void Read_RecordWithoutAColumnsValue_TakesItsDefault(string column, string expected)
    {
        byte[] file = new SqliteFileBuilder().Table("t", $"CREATE TABLE t(a INT, {column}) STRICT", [1L]).Build();

        CollectionAssert.AreEqual(new[] { $"integer:1|{expected}" }, Query(Read(file), "SELECT * FROM t"));
    }

    [TestMethod]
    [DataRow("z INT DEFAULT 'q'", "non-INT value in t.z")]
    [DataRow("z BLOB DEFAULT 5", "non-BLOB value in t.z")]
    public void Read_MissingValueWhoseDefaultIsOfAnotherType_IsRefused(string column, string expected)
    {
        byte[] file = new SqliteFileBuilder().Table("t", $"CREATE TABLE t(a INT, {column}) STRICT", [1L]).Build();

        Assert.AreEqual($"cannot load table t: {expected}", ErrorOf(file));
    }

    // Observed for all but the last two, which SQLite reads or finds malformed: SQLite puts "malformed database schema (t) - " before its reason.
    [TestMethod]
    [DataRow("CREATE TABLE t(a VARCHAR) STRICT", "unknown datatype for t.a: \"VARCHAR\"")]
    [DataRow("CREATE TABLE t(a) STRICT", "missing datatype for t.a")]
    [DataRow("CREATE TABLE t(a INT) STRICTT", "unknown table option: STRICTT")]
    [DataRow("CREATE TABLE t(a INT) STRICT,", "incomplete input")]
    [DataRow("CREATE TABLE t(a INT STRICT", "incomplete input")]
    [DataRow("CREATE TABLE t(a INT) STRICT; DROP TABLE t", "its sqlite_schema row does not hold its CREATE statement")]
    [DataRow("CREATE TABLE t(a INT PRIMARY KEY) STRICT, WITHOUT ROWID", "WITHOUT ROWID tables are not supported yet")]
    [DataRow("CREATE TABLE t(a INT, b INT AS (a)) STRICT", "generated columns are not supported yet")]
    public void Open_SchemaRowThatIsDamagedOrNotSupported_IsRefusedAndNothingIsWritten(string sql, string reason)
    {
        SqliteFileBuilder builder = new();
        builder.Table("fine", "CREATE TABLE fine(a INT) STRICT", [1L]).Table("t", sql, [1L]);
        byte[] file = builder.Build();
        byte[] original = [.. file];
        MemorySqliteFileStore files = new() { Files = { [Path] = file } };

        SqlException error = Assert.ThrowsExactly<SqlException>(() => SqliteDatabaseFile.Open("x.db", TimeProvider.System, files));

        Assert.AreEqual($"cannot load table t: {reason}", error.Message);
        CollectionAssert.AreEqual(original, files.Files[Path]);
        Assert.IsEmpty(files.Changes);
    }

    [TestMethod]
    public void Read_LongestColumnList_IsReadAndALongerOneRefused()
    {
        SqliteDatabase database = Read(new SqliteFileBuilder(65536).Table("t", WideTable(2000), [1L]).Build());

        CollectionAssert.AreEqual(new[] { "integer:1|null" }, Query(database, "SELECT c1, c2000 FROM t"));
        Assert.AreEqual("cannot load table t: too many columns on t", ErrorOf(new SqliteFileBuilder(65536).Table("t", WideTable(2001), [1L]).Build()));
    }

    private static string WideTable(int columns) =>
        $"CREATE TABLE t({string.Join(',', Enumerable.Range(1, columns).Select(number => $"c{number} INT"))}) STRICT";

    private static byte[] FileWithEveryType(uint textEncoding) => new SqliteFileBuilder(4096, 0, textEncoding)
        .Table(
            "s",
            EveryType,
            [null, 5L, 5L, "5", "5"u8.ToArray(), "5"],
            [null, long.MinValue, 0.1, string.Empty, Array.Empty<byte>(), 5L],
            [null, null, null, null, null, 5.0],
            [null, 0L, -3.0, "0x", new byte[] { 0, 255 }, "5"u8.ToArray()])
        .Table("other", "CREATE TABLE other(a)", [1L])
        .Build();

    private static string FailureOf(SqliteDatabase database, string sql) =>
        Assert.ThrowsExactly<SqlException>(() => database.Session.Execute(sql)).Message;
}
