using System.Text;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Sql;
using Snip.Csvkit.Sqlite.Connections;
using Snip.Csvkit.Sqlite.Reading;
using Snip.Csvkit.Sqlite.UnitTests.Writing;
using Snip.Csvkit.Sqlite.Writing;
using static Snip.Csvkit.Sqlite.UnitTests.Reading.DatabaseFiles;

namespace Snip.Csvkit.Sqlite.UnitTests.Reading;

/// <summary>
/// Files that hold generated columns (sqlite.org <c>gencol.html</c>), read and written back. A record leaves out the
/// VIRTUAL ones (<c>fileformat2.html</c> 2.1), so a value read into the wrong column would spoil the user's data. What is
/// read and refused was observed from the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqliteGeneratedColumnTests
{
    private const string Path = "/db/x.db";

    // VIRTUAL first, in the middle and last, STORED in the middle, an INTEGER PRIMARY KEY, and columns ALTER TABLE added.
    private const string EveryPlace =
        "CREATE TABLE t(v1 AS (a+1), id INTEGER PRIMARY KEY, a, s1 AS (a*2) STORED, b, v2 AS (s1+b), s2 TEXT AS (b) STORED, n1 DEFAULT 'q', v3 AS (n1||v2), n2)";

    private static readonly string[] EveryPlacesRows =
    [
        "integer:2|integer:1|integer:1|integer:2|integer:2|integer:4|text:2|text:q|text:q4|null",
        "integer:4|integer:2|integer:3|integer:6|integer:4|integer:10|text:4|text:q|text:q10|null",
        "integer:6|integer:3|integer:5|integer:10|integer:6|integer:16|text:6|text:z|text:z16|integer:7",
    ];

    [TestMethod]
    [DataRow(1u)]
    [DataRow(2u)]
    public void Save_FileWithBothKindsInEveryPlace_LosesNothing(uint textEncoding)
    {
        MemorySqliteFileStore files = new() { Files = { [Path] = FileWithEveryPlace(textEncoding) } };
        SqliteDatabaseFile database = SqliteDatabaseFile.Open("x.db", TimeProvider.System, files);
        database.Session.Execute("INSERT INTO other VALUES (2)");
        database.Session.Execute("INSERT INTO t(a, b) VALUES (7, 8)");
        database.Session.Commit();

        database.Save();
        SqliteDatabase saved = Read(files.Files[Path]);

        CollectionAssert.AreEqual(
            (string[])[.. EveryPlacesRows, "integer:8|integer:4|integer:7|integer:14|integer:8|integer:22|text:8|text:q|text:q22|null"],
            Query(saved, "SELECT * FROM t"));
        CollectionAssert.AreEqual(new[] { $"text:{EveryPlace}" }, Query(saved, "SELECT sql FROM sqlite_schema WHERE name = 't'"));
        Assert.AreEqual("UNIQUE constraint failed: t.v2", FailureOf(saved, "INSERT INTO t(a, b) VALUES (1, 2)"));
    }

    /// <summary>The records written have a value for each column but the VIRTUAL ones: the schema text is changed to show them.</summary>
    [TestMethod]
    public void Save_FileWithBothKinds_WritesRecordsWithoutTheVirtualOnes()
    {
        MemorySqliteFileStore files = new() { Files = { [Path] = new SqliteFileBuilder().Table("t", EveryPlace, [null, 1L, 2L, 2L, "2"]).Build() } };
        SqliteDatabaseFile database = SqliteDatabaseFile.Open("x.db", TimeProvider.System, files);
        database.Session.Execute("INSERT INTO t(a, b, n2) VALUES (5, 6, 7)");
        database.Session.Commit();

        database.Save();
        byte[] saved = files.Files[Path];
        byte[] plain = Encoding.UTF8.GetBytes("CREATE TABLE t(id INTEGER PRIMARY KEY, a, s1, b, s2, n1, n2)".PadRight(EveryPlace.Length));
        SqliteDatabase records = Read(Patch(saved, saved.AsSpan().IndexOf(Encoding.UTF8.GetBytes(EveryPlace)), plain));

        CollectionAssert.AreEqual(
            new[]
            {
                "integer:1|integer:1|integer:2|integer:2|text:2|text:q|null",
                "integer:2|integer:5|integer:10|integer:6|text:6|text:q|integer:7",
            },
            Query(records, "SELECT * FROM t"));
    }

    /// <summary>A STORED value is the file's, and is not computed again until its row is written; one that is missing is NULL.</summary>
    [TestMethod]
    public void Read_StoredValueThatIsMissingOrNotTheExpressions_IsReadAsItIs()
    {
        SqliteDatabase database = Read(new SqliteFileBuilder()
            .Table("t", "CREATE TABLE t(a, b, c AS (a+b) STORED, d AS (c+1))", [1L, 2L, 99L], [3L, 4L])
            .Build());

        CollectionAssert.AreEqual(new[] { "integer:1|integer:2|integer:99|integer:100", "integer:3|integer:4|null|null" }, Query(database, "SELECT * FROM t"));
        CollectionAssert.AreEqual(
            new[] { "integer:1|integer:9|integer:10|integer:11", "integer:3|integer:9|integer:12|integer:13" },
            Query(database, "UPDATE t SET b=9 RETURNING *"));
    }

    /// <summary>A VIRTUAL column's expression that fails for a row stops neither reading the rest nor writing the file back.</summary>
    [TestMethod]
    public void Save_VirtualColumnThatFailsForARow_KeepsTheRow()
    {
        byte[] file = new SqliteFileBuilder().Table("t", "CREATE TABLE t(v AS (abs(a)), a)", [long.MinValue], [-5L]).Table("other", "CREATE TABLE other(a)").Build();
        MemorySqliteFileStore files = new() { Files = { [Path] = file } };
        SqliteDatabaseFile database = SqliteDatabaseFile.Open("x.db", TimeProvider.System, files);
        database.Session.Execute("INSERT INTO other VALUES (2)");
        database.Session.Commit();

        database.Save();
        SqliteDatabase saved = Read(files.Files[Path]);

        CollectionAssert.AreEqual(new[] { $"integer:{long.MinValue}", "integer:-5" }, Query(saved, "SELECT a FROM t"));
        CollectionAssert.AreEqual(new[] { "integer:5" }, Query(saved, "SELECT v FROM t WHERE a = -5"));
        Assert.AreEqual("integer overflow", FailureOf(saved, "SELECT v FROM t"));
    }

    [TestMethod]
    [DataRow("INSERT INTO t(v1) VALUES(1)")]
    [DataRow("UPDATE t SET s1 = 1")]
    [DataRow("INSERT INTO t VALUES(1,2,3,4,5,6,7)")]
    [DataRow("UPDATE t SET a = 1, b = 2")]
    [DataRow("INSERT INTO t(a, b) VALUES(1, 2)")]
    [DataRow("CREATE TABLE u(a, b AS (b))")]
    [DataRow("CREATE INDEX i ON t(abs(-9223372036854775807 - 1 + v1 - v1))")]
    public void Close_AfterAStatementThatIsRefused_LeavesTheFileByteForByte(string sql)
    {
        byte[] file = FileWithEveryPlace(1);
        byte[] original = [.. file];
        MemorySqliteFileStore files = new() { Files = { [Path] = file } };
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

    // Observed, with the text changed through PRAGMA writable_schema: SQLite puts "malformed database schema (t) - " before some of them.
    [TestMethod]
    [DataRow("a, b AS (zz)", "no such column: zz")]
    [DataRow("a, b AS (b)", "generated column loop on \"b\"")]
    [DataRow("a, b AS (c), c AS (b)", "generated column loop on \"c\"")]
    [DataRow("a, b AS (random())", "non-deterministic functions prohibited in generated columns")]
    [DataRow("a, b AS (load_extension(a))", "no such function: load_extension")]
    [DataRow("a, b AS ((SELECT 1))", "subqueries prohibited in generated columns")]
    [DataRow("a AS (1)", "must have at least one non-generated column")]
    public void Open_SchemaWithAnExpressionThatIsNotAllowed_IsRefusedAndNothingIsWritten(string columns, string reason)
    {
        byte[] file = new SqliteFileBuilder().Table("t", $"CREATE TABLE t({columns})", [1L]).Build();
        byte[] original = [.. file];
        MemorySqliteFileStore files = new() { Files = { [Path] = file } };

        SqlException error = Assert.ThrowsExactly<SqlException>(() => SqliteDatabaseFile.Open("x.db", TimeProvider.System, files));

        Assert.AreEqual($"cannot load table t: {reason}", error.Message);
        CollectionAssert.AreEqual(original, files.Files[Path]);
        Assert.IsEmpty(files.Changes);
    }

    [TestMethod]
    public void Read_CircleThroughStoredColumns_IsReadAndTakesNoRow()
    {
        SqliteDatabase database = Read(new SqliteFileBuilder().Table("t", "CREATE TABLE t(a, b AS (c) STORED, c AS (b) STORED)", [1L, 2L, 3L]).Build());

        CollectionAssert.AreEqual(new[] { "integer:1|integer:2|integer:3" }, Query(database, "SELECT * FROM t"));
        Assert.AreEqual("generated column loop on \"c\"", FailureOf(database, "UPDATE t SET a = 2"));
    }

    [TestMethod]
    public void Read_LongestChainOfColumns_IsComputed()
    {
        string chain = string.Join(',', Enumerable.Range(1, 1999).Select(column => $"c{column} AS ({(column == 1999 ? "a" : $"c{column + 1}")}+1)"));
        SqliteDatabase database = Read(new SqliteFileBuilder(65536).Table("t", $"CREATE TABLE t(a, {chain})", [1L]).Build());

        CollectionAssert.AreEqual(new[] { "integer:2000" }, Query(database, "SELECT c1 FROM t"));
    }

    [TestMethod]
    public void Read_ExpressionNestedTooDeeply_IsRefused()
    {
        string deep = new string('(', 5000) + "a" + new string(')', 5000);
        byte[] file = new SqliteFileBuilder(65536).Table("t", $"CREATE TABLE t(a, b AS ({deep}))", [1L]).Build();

        Assert.StartsWith("cannot load table t: ", ErrorOf(file));
    }

    // Two records are as ALTER TABLE ADD COLUMN leaves them, without the values of the columns added last.
    private static byte[] FileWithEveryPlace(uint textEncoding) => new SqliteFileBuilder(4096, 0, textEncoding)
        .Table("t", EveryPlace, [null, 1L, 2L, 2L, "2"], [null, 3L, 6L, 4L, "4"], [null, 5L, 10L, 6L, "6", "z", 7L])
        .Table("other", "CREATE TABLE other(a)", [1L])
        .Schema("index", "iv", "t", 4L, "CREATE UNIQUE INDEX iv ON t(v2)")
        .Schema("index", "istored", "t", 4L, "CREATE INDEX istored ON t(s1, v3 DESC) WHERE v1 > 2")
        .Build();

    private static string FailureOf(SqliteDatabase database, string sql) =>
        Assert.ThrowsExactly<SqlException>(() => database.Session.Execute(sql)).Message;
}
