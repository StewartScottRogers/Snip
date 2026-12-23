using Snip.Csvkit.Sql;
using Snip.Csvkit.Sqlite.Reading;
using static Snip.Csvkit.Sqlite.UnitTests.Reading.DatabaseFiles;

namespace Snip.Csvkit.Sqlite.UnitTests.Reading;

/// <summary>Which triggers of a file the session holds and which <c>sqlite_stat</c> tables are kept beside it, and which are listed as not loaded (ADR-0299, ADR-0311).</summary>
[TestClass]
public sealed class SqliteKeptObjectsTests
{
    private const string Stat1 = "CREATE TABLE sqlite_stat1(tbl,idx,stat)";
    private const string Stat4 = "CREATE TABLE sqlite_stat4(tbl,idx,neq,nlt,ndlt,sample)";
    private const string Trigger = "CREATE TRIGGER r AFTER INSERT ON t BEGIN SELECT 1; END";

    [TestMethod]
    public void Read_TriggersAndStatistics_AreKept()
    {
        SqliteFileBuilder builder = new();
        builder.Schema("trigger", "g", "t", null, "CREATE TRIGGER g AFTER INSERT ON t BEGIN SELECT 1; END")
            .Table("t", "CREATE TABLE t(a)", [1L])
            .Table("sqlite_stat1", Stat1, ["t", null, "1"], ["t", 2L])
            .Table("sqlite_stat4", Stat4, ["t", "i", "1", "0", "0", new byte[] { 2, 1 }]);

        SqliteDatabase database = Read(builder.Build());

        Assert.IsEmpty(database.NotLoaded);
        CollectionAssert.AreEqual(new[] { "sqlite_stat1", "sqlite_stat4" }, database.Kept.Entries.Select(entry => entry.Name).ToArray());
        Assert.AreEqual("g", Triggers(database).Single().Name);
        CollectionAssert.AreEqual(new[] { "1: text:t|null|text:1", "2: text:t|integer:2" }, RowsOf(database.Kept.Statistics[0]));
        CollectionAssert.AreEqual(new[] { "1: text:t|text:i|text:1|text:0|text:0|blob:0201" }, RowsOf(database.Kept.Statistics[1]));
        CollectionAssert.AreEqual(new[] { "integer:1" }, Query(database, "SELECT a FROM t"));
    }

    /// <summary>lang_createtrigger.html: each form of the text up to the table's name, with stored texts as observed.</summary>
    [TestMethod]
    [DataRow("t", "CREATE TRIGGER r /*c*/ after insert on t begin insert into u values(1); end")]
    [DataRow("t", "CREATE TRIGGER R update of a, \"on\" on [t] begin delete from u; end")]
    [DataRow("t", "CREATE TRIGGER 'r' delete on main.t begin select 1; end -- the end")]
    [DataRow("T", "CREATE TRIGGER r BEFORE DELETE ON t FOR EACH ROW WHEN old.a > 1 BEGIN SELECT 1; END")]
    [DataRow("v", "CREATE TRIGGER \"r\" instead of update of a on v for each row when new.a>1 begin select 1; end")]
    public void Read_TriggerOnItsTableOrView_IsKept(string table, string sql)
    {
        SqliteDatabase database = Read(WithTrigger("r", table, 0L, sql));

        Assert.IsEmpty(database.NotLoaded);
        Assert.AreEqual(("r", table, sql), (Triggers(database).Single().Name, Triggers(database).Single().TableName, Triggers(database).Single().Sql));
    }

    /// <summary>
    /// The text is untrusted. If the row and the text named different tables, a change to the wrong one would be looked for.
    /// SQLite refuses the whole file for nearly all of these (observed); here the rest is read and only saving is refused.
    /// </summary>
    [TestMethod]
    [DataRow("t", 0L, null)]
    [DataRow("t", 0L, "")]
    [DataRow("t", 0L, "CREATE TRIGGER ")]
    [DataRow("t", 0L, "CREATE TRIGGER END")]
    [DataRow("t", 0L, "CREATE TRIGGER r END")]
    [DataRow("t", 0L, "CREATE TRIGGER r AFTER INSERT ON END")]
    [DataRow("t", 0L, "CREATE TRIGGER r AFTER INSERT ON t BEGIN SELECT 1;")]
    [DataRow("t", 0L, "CREATE TRIGGER r AFTER INSERT ON t BEGIN SELECT 1; \"END\"")]
    [DataRow("t", 0L, "CREATE TRIGGER r AFTER INSERT ON t BEGIN SELECT 'open; END")]
    [DataRow("t", 0L, "CREATE TRIGGER z AFTER INSERT ON t BEGIN SELECT 1; END")]
    [DataRow("t", 0L, "CREATE TRIGGER r AFTER INSERT ON u BEGIN SELECT 1; END")]
    [DataRow("u", 0L, Trigger)]
    [DataRow("t", 0L, "CREATE TEMP TRIGGER r AFTER INSERT ON t BEGIN SELECT 1; END")]
    [DataRow("t", 0L, "DROP TABLE t")]
    [DataRow("t", 7L, Trigger, DisplayName = "A root page")]
    [DataRow("none", 0L, "CREATE TRIGGER r AFTER INSERT ON none BEGIN SELECT 1; END")]
    [DataRow("i", 0L, "CREATE TRIGGER r AFTER INSERT ON i BEGIN SELECT 1; END", DisplayName = "On an index")]
    [DataRow("sqlite_sequence", 0L, "CREATE TRIGGER r AFTER INSERT ON sqlite_sequence BEGIN SELECT 1; END")]
    public void Read_TriggerThatContradictsItsRowOrTheTables_IsNotLoaded(string table, long rootPage, string? sql)
    {
        SqliteDatabase database = Read(WithTrigger("r", table, rootPage, sql));

        Assert.AreEqual(sql, database.NotLoaded.Single().Sql);
        Assert.IsEmpty(Triggers(database));
        CollectionAssert.AreEqual(new[] { "integer:1" }, Query(database, "SELECT a FROM t"));
        SqlException error = Assert.ThrowsExactly<SqlException>(() => database.Session.Execute("DROP TRIGGER IF EXISTS r"));
        Assert.AreEqual("cannot drop trigger r, which Snip could not load from the database file", error.Message);
    }

    /// <summary>A long text is read token by token, with no recursion.</summary>
    [TestMethod]
    public void Read_TriggerThatNestsDeeply_IsKept()
    {
        string deep = new('(', 50_000);
        string sql = $"CREATE TRIGGER r AFTER INSERT ON t BEGIN SELECT {deep}1{deep.Replace('(', ')')}; END";

        Assert.HasCount(1, Triggers(Read(WithTrigger("r", "t", 0L, sql))));
    }

    [TestMethod]
    public void Read_ObjectsRepeated_KeepsTheFirstOfEach()
    {
        SqliteFileBuilder builder = new();
        builder.Table("t", "CREATE TABLE t(a)")
            .Schema("trigger", "r", "t", 0L, Trigger)
            .Schema("trigger", "R", "t", 0L, "CREATE TRIGGER R AFTER DELETE ON t BEGIN SELECT 1; END")
            .Table("sqlite_stat1", Stat1, ["t", null, "1"])
            .Table("sqlite_stat1", Stat1);

        SqliteDatabase database = Read(builder.Build());

        CollectionAssert.AreEqual(new[] { "sqlite_stat1" }, database.Kept.Entries.Select(entry => entry.Name).ToArray());
        Assert.AreEqual("r", Triggers(database).Single().Name);
        CollectionAssert.AreEqual(new[] { "R", "sqlite_stat1" }, database.NotLoaded.Select(entry => entry.Name).ToArray());
    }

    [TestMethod]
    [DataRow("sqlite_stat1", "sqlite_stat1", "CREATE TABLE sqlite_stat1(tbl,idx,stat,more)")]
    [DataRow("sqlite_stat1", "sqlite_stat1", Stat4)]
    [DataRow("sqlite_stat1", "sqlite_stat1", null)]
    [DataRow("sqlite_stat1", "t", Stat1)]
    [DataRow("sqlite_stat9", "sqlite_stat9", "CREATE TABLE sqlite_stat9(tbl,idx,stat)")]
    public void Read_TableThatIsNotAsSqliteMakesIt_IsNotLoaded(string name, string table, string? sql)
    {
        SqliteFileBuilder builder = new();
        builder.Schema("table", name, table, (long)builder.AddLeaf(), sql);

        Assert.AreEqual(name, Read(builder.Build()).NotLoaded.Single().Name);
    }

    [TestMethod]
    public void Read_IndexWithAStatisticsTablesNameAndText_IsNotKept()
    {
        Assert.IsEmpty(Read(new SqliteFileBuilder().Schema("index", "sqlite_stat1", "sqlite_stat1", 0L, Stat1).Build()).Kept.Entries);
    }

    /// <summary>Damaged statistics keep no table from being read, as in SQLite (observed), but the file is not saved.</summary>
    [TestMethod]
    [DataRow(0L, DisplayName = "No page")]
    [DataRow(-1L, DisplayName = "A negative page")]
    [DataRow(99L, DisplayName = "A page past the end")]
    [DataRow(long.MaxValue, DisplayName = "The largest page")]
    [DataRow(1L, DisplayName = "The schema's page")]
    [DataRow(2L, DisplayName = "Another table's page")]
    [DataRow(3L, DisplayName = "An interior page that is its own child")]
    [DataRow(4L, DisplayName = "A cell cut off by the page's end")]
    [DataRow(5L, DisplayName = "A payload of the largest length")]
    [DataRow(6L, DisplayName = "Text that is not UTF-8")]
    public void Read_StatisticsAreDamaged_ReadsTheRest(long rootPage)
    {
        SqliteFileBuilder builder = new();
        builder.Table("t", "CREATE TABLE t(a)", [1L]);
        Assert.AreEqual(3, builder.AddInterior(3));
        builder.AddPage(LeafWithCell(4094, 0x40, 1));
        builder.AddPage(LeafWithCell(4000, [.. Enumerable.Repeat((byte)0xFF, 8), 0x7F, 1]));
        builder.AddLeaf((1, SqliteFileBuilder.RawRecord((15, [0xFF]))));
        builder.Schema("table", "sqlite_stat1", "sqlite_stat1", rootPage, Stat1);

        SqliteDatabase database = Read(builder.Build());

        Assert.AreEqual("sqlite_stat1", database.NotLoaded.Single().Name);
        CollectionAssert.AreEqual(new[] { "integer:1" }, Query(database, "SELECT a FROM t"));
    }

    /// <summary>With no table there is no row, and so no transaction the rows are loaded in.</summary>
    [TestMethod]
    [DataRow("BEGIN; ROLLBACK")]
    [DataRow("BEGIN; DROP TRIGGER r; ROLLBACK")]
    [DataRow("SAVEPOINT a; DROP VIEW v; ROLLBACK TO a; RELEASE a")]
    public void Read_ThenARollback_LeavesTheTriggerLoaded(string statements)
    {
        SqliteDatabase database = Read(new SqliteFileBuilder()
            .Schema("view", "v", "v", 0L, "CREATE VIEW v AS SELECT 1")
            .Schema("trigger", "r", "v", 0L, "CREATE TRIGGER r INSTEAD OF INSERT ON v BEGIN SELECT 1; END")
            .Build());
        Assert.IsFalse(database.Session.IsInTransaction);

        Array.ForEach(statements.Split(';'), statement => database.Session.Execute(statement));

        Assert.AreEqual("r", Triggers(database).Single().Name);
    }

    private static string[] RowsOf(SqliteStatisticsTable table) =>
        [.. table.Rows.Select(row => FormattableString.Invariant($"{row.RowId}: {string.Join('|', row.Values.Select(Show))}"))];

    private static byte[] WithTrigger(string name, string table, long rootPage, string? sql) => new SqliteFileBuilder(65536)
        .Table("t", "CREATE TABLE t(a, \"on\")", [1L])
        .Table("u", "CREATE TABLE u(a)")
        .Table("auto", "CREATE TABLE auto(id INTEGER PRIMARY KEY AUTOINCREMENT)")
        .Table("sqlite_sequence", "CREATE TABLE sqlite_sequence(name,seq)")
        .Schema("index", "i", "t", 0L, "CREATE INDEX i ON t(a)")
        .Schema("view", "v", "v", 0L, "CREATE VIEW v AS SELECT a FROM t")
        .Schema("trigger", name, table, rootPage, sql)
        .Build();

    // 1.6: a leaf's type, one cell, and where it starts.
    private static byte[] LeafWithCell(int start, params byte[] cell)
    {
        byte[] page = new byte[4096];
        page[0] = 0x0D;
        page[4] = 1;
        page[8] = (byte)(start >> 8);
        page[9] = (byte)start;
        cell.AsSpan(0, Math.Min(cell.Length, page.Length - start)).CopyTo(page.AsSpan(start));
        return page;
    }
}
