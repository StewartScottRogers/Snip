using Snip.Csvkit.Sql;
using Snip.Csvkit.Sql.Execution.Statements;
using Snip.Csvkit.Sqlite.Reading;
using Snip.Csvkit.Sqlite.Writing;
using static Snip.Csvkit.Sqlite.UnitTests.Reading.DatabaseFiles;

namespace Snip.Csvkit.Sqlite.UnitTests.Reading;

/// <summary>The schema table (fileformat2.html 2.6) and the tables and indexes a session gets from it.</summary>
[TestClass]
public sealed class SqliteSessionLoaderTests
{
    [TestMethod]
    public void Read_TablesAndRows_RunsTheirCreateTextAndFillsThem()
    {
        byte[] file = new SqliteFileBuilder()
            .Table("t", "CREATE TABLE t(a INTEGER, \"b c\" TEXT DEFAULT 'none', r REAL)", [1L, "x", 1L], [null, null, 2.5])
            .Table("empty", "CREATE TABLE empty(a)")
            .Build();

        SqliteDatabase database = Read(file);

        // 2.1: an integer stored in a REAL column is read back as a REAL.
        CollectionAssert.AreEqual(new[] { "integer:1|text:x|real:1", "null|null|real:2.5" }, Query(database, "SELECT a, \"b c\", r FROM t"));
        Assert.IsEmpty(Query(database, "SELECT * FROM empty"));
        Assert.IsFalse(database.Session.IsInTransaction);
        Assert.IsEmpty(database.NotLoaded);
    }

    // The CREATE text went through the Sql library, so the table's constraints hold for later rows.
    [TestMethod]
    public void Read_ConstraintsAndIndexes_HoldForNewRows()
    {
        SqliteFileBuilder builder = new();
        builder.Table("t", "CREATE TABLE t(a UNIQUE, b NOT NULL, c)", [1L, 1L, 1L])
            .Schema("index", "sqlite_autoindex_t_1", "t", 90L, null)
            .Schema("index", "byC", "t", 91L, "CREATE UNIQUE INDEX byC ON t(c)");
        SqliteDatabase database = Read(builder.Build());

        Assert.AreEqual("UNIQUE constraint failed: t.a", FailureOf(database, "INSERT INTO t VALUES(1, 2, 2)"));
        Assert.AreEqual("NOT NULL constraint failed: t.b", FailureOf(database, "INSERT INTO t VALUES(2, NULL, 2)"));
        Assert.AreEqual("UNIQUE constraint failed: t.c", FailureOf(database, "INSERT INTO t VALUES(2, 2, 1)"));
        Assert.IsEmpty(database.NotLoaded);
    }

    // 2.3: an INTEGER PRIMARY KEY column is stored as NULL; its value is the rowid.
    [TestMethod]
    [DataRow("CREATE TABLE t(id INTEGER PRIMARY KEY, a)")]
    [DataRow("CREATE TABLE t(rowid INTEGER PRIMARY KEY, a)")]
    [DataRow("CREATE TABLE t(ROWID INTEGER, oid INTEGER, PRIMARY KEY(rowid))")]
    public void Read_IntegerPrimaryKey_IsTheRowId(string sql)
    {
        SqliteFileBuilder builder = new();
        int leaf = builder.AddLeaf((7, builder.Record(null, 1L)), (9, builder.Record(null, 2L)));

        SqliteDatabase database = Read(builder.Schema("table", "t", "t", (long)leaf, sql).Build());

        CollectionAssert.AreEqual(new[] { "integer:7|integer:1", "integer:9|integer:2" }, Query(database, "SELECT * FROM t"));
    }

    [TestMethod]
    public void Read_ColumnNamedRowId_KeepsTheRowIds()
    {
        SqliteFileBuilder builder = new();
        int leaf = builder.AddLeaf((7, builder.Record("a", "b")));
        SqliteDatabase database = Read(builder.Schema("table", "t", "t", (long)leaf, "CREATE TABLE t(rowid, OID)").Build());

        Assert.AreEqual(1, database.Session.Execute("DELETE FROM t WHERE _rowid_ = 7 AND rowid = 'a'").RowsAffected);
    }

    [TestMethod]
    public void Read_ColumnsHidingEveryRowIdName_KeepsTheRowIds()
    {
        SqliteFileBuilder builder = new();
        int leaf = builder.AddLeaf((7, builder.Record("a", "b", "c")));
        SqliteDatabase database = Read(builder.Schema("table", "t", "t", (long)leaf, "CREATE TABLE t(rowid, oid, _rowid_)").Build());

        CollectionAssert.AreEqual(new[] { "text:a|text:b|text:c" }, Query(database, "SELECT * FROM t"));
        Assert.AreEqual(7L, database.Session.Catalogue.MainObjects.OfType<SqlSchemaTable>().Single().Rows.Single().RowId);
    }

    // 2.1: records written before ALTER TABLE ADD COLUMN are short; the missing columns take their defaults. Values past
    // the last column are ignored (observed, with a schema edited to one column fewer).
    [TestMethod]
    public void Read_RecordsShorterAndLongerThanTheTable_TakeDefaultsAndDropTheRest()
    {
        byte[] file = new SqliteFileBuilder()
            .Table("t", "CREATE TABLE t(a, b TEXT DEFAULT 5, c)", [1L], [2L, "x", "y", "z"], [3L, "w"], [4L])
            .Build();

        string[] rows = Query(Read(file), "SELECT * FROM t");

        CollectionAssert.AreEqual(new[] { "integer:1|text:5|null", "integer:2|text:x|text:y", "integer:3|text:w|null", "integer:4|text:5|null" }, rows);
    }

    // A 2,000-column table of 30,000 empty records would hold 60 million values from a 200 KB file.
    [TestMethod]
    public void Read_ShortRecordsUnderAWideTable_IsRefused()
    {
        SqliteFileBuilder builder = new(65536);
        List<(int Child, long Key)> leaves = [];
        for (long first = 1; first <= 30_000; first += 5000)
        {
            leaves.Add((builder.AddLeaf([.. Enumerable.Range(0, 5000).Select(index => (first + index, new byte[] { 1 }))]), first + 4999));
        }

        int root = builder.AddInterior(leaves[^1].Child, [.. leaves[..^1]]);
        builder.Schema("table", "t", "t", (long)root, $"CREATE TABLE t({ColumnNames(2000)})");

        Assert.AreEqual("the database's records leave out more than 50000000 values", ErrorOf(builder.Build()));
    }

    [TestMethod]
    public void Read_MoreThan2000Columns_IsRefused()
    {
        Assert.AreEqual("cannot load table t: too many columns on t", ErrorOf(SchemaOnly("table", $"CREATE TABLE t({ColumnNames(2001)})")));
    }

    // 2.6.3: one row per AUTOINCREMENT table, the largest rowid it ever held.
    [TestMethod]
    public void Read_SequenceTable_KeepsTheFilesSequences()
    {
        byte[] file = new SqliteFileBuilder()
            .Table("sqlite_sequence", "CREATE TABLE sqlite_sequence(name,seq)", ["gone", 5L], ["t", 40L])
            .Table("t", "CREATE TABLE t(id INTEGER PRIMARY KEY AUTOINCREMENT)", [[null]])
            .Build();

        SqliteDatabase database = Read(file);

        CollectionAssert.AreEqual(new[] { "text:gone|integer:5", "text:t|integer:40" }, Query(database, "SELECT * FROM sqlite_sequence"));
        database.Session.Execute("INSERT INTO t VALUES(NULL)");
        CollectionAssert.AreEqual(new[] { "integer:1", "integer:41" }, Query(database, "SELECT id FROM t"));
        Assert.IsEmpty(database.NotLoaded);
    }

    // autoinc.html: the table stays when the last AUTOINCREMENT table is dropped.
    [TestMethod]
    public void Read_SequenceTableAlone_IsKept()
    {
        byte[] file = new SqliteFileBuilder().Table("sqlite_sequence", "CREATE TABLE sqlite_sequence(name,seq)").Build();

        Assert.IsEmpty(Query(Read(file), "SELECT * FROM sqlite_sequence"));
    }

    // The views come before what they read, in an order CREATE VIEW allows.
    [TestMethod]
    public void Read_Views_CanBeQueried()
    {
        SqliteFileBuilder builder = new();
        builder.Schema("view", "w", "w", 0L, "CREATE VIEW w(n) AS SELECT count(*) FROM v")
            .Schema("view", "v", "v", null, "CREATE VIEW v AS SELECT a, b FROM t WHERE a > 1 -- the large ones")
            .Table("t", "CREATE TABLE t(a, b)", [1L, "x"], [2L, "y"], [3L, "z"]);

        SqliteDatabase database = Read(builder.Build());

        CollectionAssert.AreEqual(new[] { "integer:2|text:y", "integer:3|text:z" }, Query(database, "SELECT * FROM v"));
        CollectionAssert.AreEqual(new[] { "integer:2" }, Query(database, "SELECT n FROM w"));
        Assert.IsFalse(database.Session.IsInTransaction);
        Assert.IsEmpty(database.NotLoaded);
    }

    // Loading runs no view, so views that could never run keep nothing from being read.
    [TestMethod]
    public void Read_CircularAndDeepViews_FailOnlyWhenQueried()
    {
        SqliteFileBuilder builder = new(65536);
        builder.Table("t", "CREATE TABLE t(a)", [1L])
            .Schema("view", "a", "a", 0L, "CREATE VIEW a AS SELECT * FROM b")
            .Schema("view", "b", "b", 0L, "CREATE VIEW b AS SELECT * FROM a")
            .Schema("view", "deep", "deep", 0L, $"CREATE VIEW deep AS SELECT {string.Concat(Enumerable.Repeat("1+", 999))}1");

        SqliteDatabase database = Read(builder.Build());

        Assert.AreEqual("view a is circularly defined", FailureOf(database, "SELECT * FROM a"));
        CollectionAssert.AreEqual(new[] { "integer:1000" }, Query(database, "SELECT * FROM deep"));
        CollectionAssert.AreEqual(new[] { "integer:1" }, Query(database, "SELECT * FROM t"));
    }

    // The text could be any SQL. Only a view exactly as SQLite stores it is run; the rest of the file is still read.
    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("DROP TABLE t")]
    [DataRow("DELETE FROM t")]
    [DataRow("CREATE TABLE v(a)")]
    [DataRow("CREATE INDEX v ON t(a)")]
    [DataRow("CREATE VIEW v AS SELECT 1; DROP TABLE t")]
    [DataRow("CREATE VIEW u AS SELECT 1")]
    [DataRow("CREATE VIEW V AS SELECT 1")]
    [DataRow("CREATE VIEW main.v AS SELECT 1")]
    [DataRow("CREATE TEMP VIEW v AS SELECT 1")]
    [DataRow("CREATE VIEW IF NOT EXISTS v AS SELECT 1")]
    [DataRow("create view v AS SELECT 1")]
    [DataRow("CREATE VIEW v AS SELECT 1;")]
    [DataRow("CREATE VIEW v AS SELECT 1 ")]
    [DataRow("CREATE VIEW v AS SELECT * FROM temp.t")]
    [DataRow("CREATE VIEW v AS SELECT ?")]
    [DataRow("CREATE VIEW v AS SELECT row_number() OVER () FROM t", DisplayName = "Outside the Sql library's subset")]
    public void Read_ViewThatCannotBeHeldAsItIs_IsListedAsNotLoaded(string? sql)
    {
        SqliteFileBuilder builder = new();
        builder.Table("t", "CREATE TABLE t(a)", [1L]).Schema("view", "v", "v", 0L, sql);

        SqliteDatabase database = Read(builder.Build());

        Assert.AreEqual(sql, database.NotLoaded.Single().Sql);
        CollectionAssert.AreEqual(new[] { "text:table|text:t" }, Query(database, "SELECT type, name FROM sqlite_schema"));
        CollectionAssert.AreEqual(new[] { "integer:1" }, Query(database, "SELECT a FROM t"));
    }

    [TestMethod]
    public void Read_ViewRowRepeated_ListsTheSecondAsNotLoaded()
    {
        SqliteFileBuilder builder = new();
        builder.Schema("view", "v", "v", 0L, "CREATE VIEW v AS SELECT 1").Schema("view", "v", "v", 0L, "CREATE VIEW v AS SELECT 1");

        Assert.AreEqual("v", Read(builder.Build()).NotLoaded.Single().Name);
    }

    [TestMethod]
    [DataRow("view", "v", "t", "CREATE VIEW v AS SELECT 1")]
    [DataRow("view", "t", "t", "CREATE VIEW t AS SELECT 1")]
    [DataRow("view", "sqlite_v", "sqlite_v", "CREATE VIEW sqlite_v AS SELECT 1")]
    public void Read_ViewWhoseRowContradictsItOrTheTables_IsListedAsNotLoaded(string type, string name, string table, string sql)
    {
        SqliteFileBuilder builder = new();
        builder.Table("t", "CREATE TABLE t(a)", [1L]).Schema(type, name, table, 0L, sql);

        Assert.AreEqual(name, Read(builder.Build()).NotLoaded.Single().Name);
    }

    [TestMethod]
    [DataRow("CREATE TABLE t(a) WITHOUT ROWID", "PRIMARY KEY missing on table t")]
    [DataRow("CREATE VIRTUAL TABLE t USING fts5(a)", "near \"VIRTUAL\": syntax error")]
    [DataRow("CREATE TABLE t(a,,)", "near \",\": syntax error")]
    [DataRow("CREATE TABLE t(a, a)", "duplicate column name: a")]
    public void Read_TableTheSessionCannotHold_NamesTheTableAndWhy(string sql, string reason)
    {
        Assert.AreEqual($"cannot load table t: {reason}", ErrorOf(SchemaOnly("table", sql)));
    }

    [TestMethod]
    [DataRow("table", null)]
    [DataRow("table", "")]
    [DataRow("table", "DROP TABLE t")]
    [DataRow("table", "CREATE TABLE t(a); CREATE TABLE u(a)")]
    [DataRow("table", "CREATE TABLE u(a)")]
    [DataRow("table", "CREATE TABLE main.t(a)")]
    [DataRow("table", "CREATE TEMP TABLE t(a)")]
    [DataRow("table", "CREATE TABLE IF NOT EXISTS t(a)")]
    [DataRow("table", "CREATE TABLE t AS SELECT 1")]
    [DataRow("table", "CREATE INDEX t ON t(a)")]
    [DataRow("index", "CREATE TABLE t(a)")]
    [DataRow("index", "CREATE INDEX u ON t(a)")]
    [DataRow("index", "CREATE INDEX t ON u(a)")]
    [DataRow("index", "CREATE INDEX IF NOT EXISTS t ON t(a)")]
    [DataRow("table", "CREATE VIEW t AS SELECT 1")]
    public void Read_SchemaTextThatIsNotTheRowsCreateStatement_IsNotRun(string type, string? sql)
    {
        Assert.AreEqual($"cannot load {type} t: its sqlite_schema row does not hold its CREATE statement", ErrorOf(SchemaOnly(type, sql)));
    }

    // Observed, with the constraints added to the schema's text through PRAGMA writable_schema: SQLite checks them only on
    // writing. The errors are its own, but for `SET a = 8`: SQLite checks only what an UPDATE sets, so it lets b stay NULL.
    [TestMethod]
    public void Read_RowsBreakingCheckAndNotNull_AreReadAndLaterStatementsAreChecked()
    {
        byte[] file = new SqliteFileBuilder().Table("t", "CREATE TABLE t(a CHECK(a>5), b NOT NULL)", [1L, null], [null, 2L], [7L, 3L]).Build();

        SqliteDatabase database = Read(file);

        CollectionAssert.AreEqual(new[] { "integer:1|null", "null|integer:2", "integer:7|integer:3" }, Query(database, "SELECT * FROM t"));
        Assert.AreEqual("CHECK constraint failed: a>5", FailureOf(database, "INSERT INTO t VALUES(1, 1)"));
        Assert.AreEqual("NOT NULL constraint failed: t.b", FailureOf(database, "INSERT INTO t VALUES(8, NULL)"));
        Assert.AreEqual("CHECK constraint failed: a>5", FailureOf(database, "UPDATE t SET a = 1 WHERE b = 3"));
        Assert.AreEqual("NOT NULL constraint failed: t.b", FailureOf(database, "UPDATE t SET b = b WHERE a = 1"));
        Assert.AreEqual("NOT NULL constraint failed: t.b", FailureOf(database, "UPDATE t SET a = 8 WHERE a = 1"));
        Assert.AreEqual(1, database.Session.Execute("UPDATE t SET a = 8, b = 9 WHERE a = 1").RowsAffected);
    }

    // Observed: a SELECT never evaluates the CHECK, an INSERT does. 400 million zeros would take seconds for each row.
    [TestMethod]
    [DataRow("abs(-9223372036854775807-1)>0", DisplayName = "Fails")]
    [DataRow("length(hex(zeroblob(400000000)))>0", DisplayName = "Slow")]
    public void Read_CheckThatFailsOrIsSlow_IsNotEvaluated(string check)
    {
        byte[] file = new SqliteFileBuilder().Table("t", $"CREATE TABLE t(a CHECK({check}))", [1L], [2L]).Build();

        CollectionAssert.AreEqual(new[] { "integer:1", "integer:2" }, Query(Read(file), "SELECT a FROM t"));
    }

    // Observed for the UNIQUE index: the rows are read and an INSERT of the key is refused. SQLite trusts the index to hold
    // one row of a key, so its `WHERE a = 1` returns 1 row and its DELETE removes 1; here every row is tested.
    [TestMethod]
    [DataRow("CREATE TABLE t(a UNIQUE, b)", null, DisplayName = "UNIQUE")]
    [DataRow("CREATE TABLE t(a PRIMARY KEY, b)", null, DisplayName = "PRIMARY KEY")]
    [DataRow("CREATE TABLE t(a, b)", "CREATE UNIQUE INDEX i ON t(a)", DisplayName = "UNIQUE index")]
    [DataRow("CREATE TABLE t(a, b)", "CREATE UNIQUE INDEX i ON t(abs(a))", DisplayName = "UNIQUE index of an expression")]
    public void Read_TwoRowsOfOneUniqueKey_AreBothReadAndTheKeyStaysTaken(string table, string? index)
    {
        SqliteFileBuilder builder = new();
        builder.Table("t", table, [1L, "x"], [1L, "y"], [2L, "z"]);
        if (index is not null)
        {
            builder.Schema("index", "i", "t", 90L, index);
        }

        SqliteDatabase database = Read(builder.Build());

        CollectionAssert.AreEqual(new[] { "text:x", "text:y" }, Query(database, "SELECT b FROM t WHERE a = 1"));
        StringAssert.StartsWith(FailureOf(database, "INSERT INTO t VALUES(1, 'n')"), "UNIQUE constraint failed: ");
        Assert.AreEqual(1, database.Session.Execute("DELETE FROM t WHERE b = 'x'").RowsAffected);
        StringAssert.StartsWith(FailureOf(database, "INSERT INTO t VALUES(1, 'n')"), "UNIQUE constraint failed: ");
        Assert.AreEqual(1, database.Session.Execute("DELETE FROM t WHERE a = 1").RowsAffected);
        Assert.AreEqual(1, database.Session.Execute("INSERT INTO t VALUES(1, 'n')").RowsAffected);
        CollectionAssert.AreEqual(new[] { "integer:2|text:z", "integer:1|text:n" }, Query(database, "SELECT * FROM t"));
    }

    // Observed for two rows: OR REPLACE deletes only the one with the larger rowid, so the key is there twice again, and an
    // upsert's DO UPDATE acts on that one. Concluded from that, not measured: of three rows it is still one, the largest, and
    // UPDATE OR REPLACE picks as INSERT does. A row put in is the largest from then on.
    [TestMethod]
    [DataRow("1,2", "INSERT OR REPLACE INTO t VALUES(1, 'r')", "1:r1,3:r")]
    [DataRow("1,2", "INSERT INTO t VALUES(1, 'r') ON CONFLICT(a) DO UPDATE SET a = 7, b = b || '+' || excluded.b", "1:r1,2:r2+r")]
    [DataRow("1,2", "INSERT INTO t VALUES(1, 'r') ON CONFLICT(a) DO UPDATE SET a = 7 WHERE b = 'r1'", "1:r1,2:r2")]
    [DataRow("1,2,3", "INSERT OR REPLACE INTO t VALUES(1, 'r')", "1:r1,2:r2,4:r")]
    [DataRow("1,2,3", "INSERT INTO t VALUES(1, 'r') ON CONFLICT DO UPDATE SET a = 7, b = 'u'", "1:r1,2:r2,3:u")]
    [DataRow("1,2", "INSERT OR REPLACE INTO t VALUES(1, 'r'), (1, 's')", "1:r1,4:s")]
    [DataRow("-9,-2", "INSERT OR REPLACE INTO t VALUES(1, 'r')", "-9:r-9,-1:r")]
    [DataRow("-9,4", "INSERT INTO t VALUES(1, 'r') ON CONFLICT(a) DO UPDATE SET a = 7, b = 'u'", "-9:r-9,4:u")]
    [DataRow("1,2", "INSERT OR REPLACE INTO t(rowid, a, b) VALUES(2, 1, 'r')", "2:r", DisplayName = "The rowid's row goes first, then the largest left")]
    [DataRow("1,2,3", "UPDATE OR REPLACE t SET a = 1 WHERE rowid = 3", "1:r1,3:r3")]
    [DataRow("1,2,3", "UPDATE OR REPLACE t SET a = 1 WHERE rowid = 1", "1:r1,2:r2")]
    public void Read_RowsOfOneUniqueKey_TheOneWithTheLargestRowIdIsReplacedOrUpdated(string rowIds, string sql, string expected)
    {
        SqliteFileBuilder builder = new();
        (long, byte[])[] rows = [.. rowIds.Split(',').Select(rowId => (long.Parse(rowId, System.Globalization.CultureInfo.InvariantCulture), builder.Record(1L, "r" + rowId)))];
        SqliteDatabase database = Read(builder.Schema("table", "t", "t", (long)builder.AddLeaf(rows), "CREATE TABLE t(a UNIQUE, b)").Build());
        string before = string.Join(',', Query(database, NamedRows));

        database.Session.Execute(sql);

        Assert.AreEqual("text:" + expected.Replace(",", ",text:", StringComparison.Ordinal), string.Join(',', Query(database, NamedRows)));
        database.Session.Rollback();
        Assert.AreEqual(before, string.Join(',', Query(database, NamedRows)));
        Assert.AreEqual("UNIQUE constraint failed: t.a", FailureOf(database, "INSERT INTO t VALUES(1, 'n')"));
    }

    // Each constraint finds its own row, the latest made first (observed for rows that break none; concluded for these). A row
    // that is gone by then is in nobody's way.
    [TestMethod]
    [DataRow("1,4 1,5 2,3 3,3", "1:r1,3:r3,5:r")]
    [DataRow("1,4 2,3 1,3", "2:r2,4:r", DisplayName = "One row is the largest of both, so the other index's next one goes too")]
    public void Read_RowsOfTwoUniqueKeys_OrReplaceDeletesOneForEachIndex(string keys, string expected)
    {
        object?[][] rows = [.. keys.Split(' ').Select((key, index) => new object?[] { (long)(key[0] - '0'), (long)(key[2] - '0'), $"r{index + 1}" })];
        SqliteFileBuilder builder = new();
        builder.Table("t", "CREATE TABLE t(a UNIQUE, c, b)", rows).Schema("index", "i", "t", 90L, "CREATE UNIQUE INDEX i ON t(c)");
        SqliteDatabase database = Read(builder.Build());

        database.Session.Execute("INSERT OR REPLACE INTO t VALUES(1, 3, 'r')");

        Assert.AreEqual("text:" + expected.Replace(",", ",text:", StringComparison.Ordinal), string.Join(',', Query(database, NamedRows)));
    }

    [TestMethod]
    public void Read_RowsBreakingConstraints_AreReadAgainAfterTheDatabaseIsWritten()
    {
        SqliteFileBuilder builder = new();
        builder.Table("t", "CREATE TABLE t(a UNIQUE CHECK(a>5), b NOT NULL, c)", [1L, null, 1L], [1L, null, 1L])
            .Schema("index", "i", "t", 90L, "CREATE UNIQUE INDEX i ON t(c)");
        MemoryStream written = new();

        SqliteDatabaseWriter.Write(Read(builder.Build()).Session.Catalogue, SqliteKeptObjects.None, new SqliteFileSettings(), written);

        CollectionAssert.AreEqual(new[] { "integer:1|null|integer:1", "integer:1|null|integer:1" }, Query(Read(written.ToArray()), "SELECT * FROM t"));
    }

    // Like a CHECK, a UNIQUE index's expression is evaluated only for a statement that writes. SQLite would then look in the
    // index itself; Snip does not read it (ADR-0172), so it cannot tell whether that row has the key.
    [TestMethod]
    [DataRow("t(abs(a))", "integer overflow", DisplayName = "Fails for one row")]
    [DataRow("t(a) WHERE abs(a) > 0", "integer overflow", DisplayName = "A partial index's WHERE fails for one row")]
    [DataRow("t(CASE a WHEN 3 THEN 3 ELSE zeroblob(2000000000) END)", "string or blob too big", DisplayName = "Past the limit on a value's size")]
    public void Read_UniqueIndexExpressionThatFails_ReadsTheRowsAndFailsALaterInsert(string index, string expected)
    {
        SqliteFileBuilder builder = new();
        builder.Table("t", "CREATE TABLE t(a)", [1L], [long.MinValue], [2L]).Schema("index", "i", "t", 90L, $"CREATE UNIQUE INDEX i ON {index}");

        SqliteDatabase database = Read(builder.Build());

        string[] rows = ["integer:1", "integer:-9223372036854775808", "integer:2"];
        CollectionAssert.AreEqual(rows, Query(database, "SELECT a FROM t"));
        Assert.AreEqual(expected, FailureOf(database, "INSERT INTO t VALUES(3)"));
        CollectionAssert.AreEqual(rows, Query(database, "SELECT a FROM t"));
    }

    // 400 million zeros would take seconds for each row.
    [TestMethod]
    public void Read_SlowUniqueIndexExpression_IsNotEvaluatedToReadOrDelete()
    {
        SqliteFileBuilder builder = new();
        builder.Table("t", "CREATE TABLE t(a)", [1L], [2L]).Schema("index", "i", "t", 90L, "CREATE UNIQUE INDEX i ON t(length(hex(zeroblob(400000000))) + a)");

        SqliteDatabase database = Read(builder.Build());

        CollectionAssert.AreEqual(new[] { "integer:1", "integer:2" }, Query(database, "SELECT a FROM t"));
        Assert.AreEqual(1, database.Session.Execute("DELETE FROM t WHERE a = 1").RowsAffected);
        database.Session.Rollback();
        CollectionAssert.AreEqual(new[] { "integer:1", "integer:2" }, Query(database, "SELECT a FROM t"));
    }

    // Observed: a missing value is NULL when its DEFAULT is anything but a constant, and in a NOT NULL column without one.
    [TestMethod]
    [DataRow("z DEFAULT (abs(-9223372036854775807-1))", "null", DisplayName = "Fails")]
    [DataRow("z DEFAULT (hex(zeroblob(400000000)))", "null", DisplayName = "Slow")]
    [DataRow("z NOT NULL", "null")]
    [DataRow("z NOT NULL DEFAULT 3 CHECK(z>5)", "integer:3")]
    public void Read_RecordWithoutAColumnsValue_TakesAConstantDefaultOrNull(string column, string expected)
    {
        byte[] file = new SqliteFileBuilder().Table("t", $"CREATE TABLE t(a, {column})", [1L]).Build();

        CollectionAssert.AreEqual(new[] { $"integer:1|{expected}" }, Query(Read(file), "SELECT * FROM t"));
    }

    // Observed, with the same rows written through PRAGMA writable_schema.
    [TestMethod]
    [DataRow("gizmo", "t", 0L, "malformed database schema (t)")]
    [DataRow(null, "t", 0L, "malformed database schema (t)")]
    [DataRow("table", null, 0L, "malformed database schema (t)")]
    [DataRow("table", "t", "abc", "malformed database schema (t) - invalid rootpage")]
    public void Read_CorruptSchemaRow_IsAMalformedSchema(string? type, string? table, object rootPage, string expected)
    {
        Assert.AreEqual(expected, ErrorOf(new SqliteFileBuilder().Schema(type, "t", table, rootPage, "CREATE TABLE t(a)").Build()));
    }

    [TestMethod]
    public void Read_SchemaRowWithoutANameOrColumn_IsMalformed()
    {
        SqliteFileBuilder builder = new();

        Assert.AreEqual("database disk image is malformed", ErrorOf(new SqliteFileBuilder().Schema("table", 1L, "t", 0L, null).Build()));
        Assert.AreEqual("database disk image is malformed", ErrorOf(builder.SchemaRecord(builder.Record("table", "t", "t", 2L)).Build()));
    }

    private const string NamedRows = "SELECT rowid || ':' || b FROM t";

    private static byte[] SchemaOnly(string type, string? sql)
    {
        SqliteFileBuilder builder = new(65536);
        return builder.Schema(type, "t", "t", (long)builder.AddLeaf(), sql).Build();
    }

    private static string ColumnNames(int count) => string.Join(',', Enumerable.Range(1, count).Select(number => $"c{number}"));

    private static string FailureOf(SqliteDatabase database, string sql) =>
        Assert.ThrowsExactly<SqlException>(() => database.Session.Execute(sql)).Message;
}
