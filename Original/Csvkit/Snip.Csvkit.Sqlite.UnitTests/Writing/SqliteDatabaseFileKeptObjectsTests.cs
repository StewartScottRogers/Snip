using Snip.Csvkit.Sql;
using Snip.Csvkit.Sqlite.Connections;
using Snip.Csvkit.Sqlite.Reading;
using Snip.Csvkit.Sqlite.UnitTests.Reading;
using Snip.Csvkit.Sqlite.Writing;

namespace Snip.Csvkit.Sqlite.UnitTests.Writing;

/// <summary>What a save does with the triggers and <c>sqlite_stat</c> tables of the file it replaces (ADR-0299).</summary>
[TestClass]
public sealed class SqliteDatabaseFileKeptObjectsTests
{
    private const string Path = "/db/x.db";
    private const string OnT = "CREATE TRIGGER  r after insert on t -- why\nbegin insert into u values('é'); end";
    private const string OnV = "CREATE TRIGGER s INSTEAD OF INSERT ON v BEGIN SELECT 1; END";

    private static readonly string[] AllRows =
    [
        "1: text:t|text:i|text:3 1",
        "2: text:t|text:sqlite_autoindex_t_1|text:3 1",
        "5: text:u|text:iu|text:2 é",
        "6: text:T|text:I|null",
        "7: null|null|blob:00FF",
        "9: text:u",
    ];

    [TestMethod]
    [DataRow(1u)]
    [DataRow(3u)]
    public void Save_FileWithTriggersAndStatistics_KeepsThemExactly(uint textEncoding)
    {
        MemorySqliteFileStore files = StoreWithEverything(textEncoding);

        SaveAfter(files, "INSERT INTO u VALUES (5)", "CREATE TABLE new(a)");

        SqliteDatabase saved = DatabaseFiles.Read(files.Files[Path]);
        Assert.IsEmpty(saved.NotLoaded);
        CollectionAssert.AreEqual(AllRows, RowsOf(saved));
        CollectionAssert.AreEqual(new[] { $"r t 0 {OnT}", $"s v 0 {OnV}" }, TriggersOf(saved));
        CollectionAssert.AreEqual(new[] { "integer:1", "integer:5" }, DatabaseFiles.Query(saved, "SELECT * FROM u"));
    }

    [TestMethod]
    public void Save_StatisticsOverManyPages_KeepsEveryRow()
    {
        SqliteFileBuilder builder = new(512);
        int[] leaves = [.. Enumerable.Range(0, 40).Select(leaf => builder.AddLeaf((leaf + 1, builder.Record("t", $"i{leaf}", new string('9', 2000)))))];
        int root = builder.AddInterior(leaves[^1], [.. leaves[..^1].Select((page, index) => (page, index + 1L))]);
        builder.Schema("table", "sqlite_stat1", "sqlite_stat1", (long)root, "CREATE TABLE sqlite_stat1(tbl,idx,stat)");
        MemorySqliteFileStore files = new() { Files = { [Path] = builder.Build() } };
        string[] before = RowsOf(DatabaseFiles.Read(files.Files[Path]));
        Assert.HasCount(40, before);

        SaveAfter(files, "CREATE TABLE t(a)");

        CollectionAssert.AreEqual(before, RowsOf(DatabaseFiles.Read(files.Files[Path])));
    }

    /// <summary>SQLite would have run the trigger, so what it does would be missing from the file.</summary>
    [TestMethod]
    [DataRow("INSERT INTO t VALUES (9)")]
    [DataRow("UPDATE t SET a = 1")]
    [DataRow("DELETE FROM t")]
    [DataRow("REPLACE INTO t VALUES (1)")]
    [DataRow("INSERT INTO t VALUES (9); DELETE FROM t WHERE a = 9")]
    [DataRow("INSERT INTO t VALUES (9); DROP INDEX i")]
    public void Save_TableWithATriggerWasWrittenTo_IsRefusedAndTheFileUntouched(string statements)
    {
        MemorySqliteFileStore files = StoreWithEverything();
        byte[] original = files.Files[Path];
        byte[] copy = [.. original];

        SqlException error = Assert.ThrowsExactly<SqlException>(() => SaveAfter(files, statements.Split(';')));

        Assert.AreEqual("cannot save database /db/x.db: table t was written to, and Snip does not run its trigger r", error.Message);
        Assert.AreSame(original, files.Files[Path]);
        CollectionAssert.AreEqual(copy, original);
        Assert.IsEmpty(files.Changes);
    }

    [TestMethod]
    [DataRow("SELECT * FROM t")]
    [DataRow("UPDATE t SET a = 2 WHERE a = 77", DisplayName = "No row, so no trigger runs (observed)")]
    [DataRow("CREATE INDEX j ON t(a)")]
    [DataRow("CREATE TEMP TABLE t(a); INSERT INTO t VALUES (1)", DisplayName = "Another table of the name")]
    [DataRow("CREATE TABLE r(a); INSERT INTO r VALUES (1)", DisplayName = "A trigger's name is free for a table (observed)")]
    public void Save_TableWithATriggerWasNotWrittenTo_KeepsTheTrigger(string statements)
    {
        MemorySqliteFileStore files = StoreWithEverything();

        SaveAfter(files, statements.Split(';'));

        CollectionAssert.AreEqual(new[] { $"r t 0 {OnT}", $"s v 0 {OnV}" }, TriggersOf(DatabaseFiles.Read(files.Files[Path])));
    }

    /// <summary>
    /// Observed: DROP TABLE and DROP VIEW take the object's triggers, DROP TABLE the statistics of exactly its name, and DROP
    /// INDEX those of its own. An object made again under the name gets none of them back.
    /// </summary>
    [TestMethod]
    [DataRow("DROP TABLE t", "s", "5 6 7 9")]
    [DataRow("DROP TABLE t; CREATE TABLE t(a UNIQUE); CREATE INDEX i ON t(a); INSERT INTO t VALUES (1)", "s", "5 6 7 9")]
    [DataRow("DROP VIEW v; CREATE VIEW v AS SELECT a FROM t", "r", "1 2 5 6 7 9")]
    [DataRow("DROP INDEX i", "r s", "2 5 6 7 9")]
    [DataRow("DROP TABLE u; DROP TABLE t; DROP VIEW v", "", "6 7")]
    public void Save_AfterADrop_LeavesOutItsTriggersAndStatistics(string statements, string triggers, string rowIds)
    {
        MemorySqliteFileStore files = StoreWithEverything();

        SaveAfter(files, statements.Split(';'));

        SqliteDatabase saved = DatabaseFiles.Read(files.Files[Path]);
        Assert.IsEmpty(saved.NotLoaded);
        Assert.AreEqual(triggers, string.Join(' ', saved.Kept.Triggers.Select(trigger => trigger.Entry.Name)));
        Assert.AreEqual(rowIds, string.Join(' ', saved.Kept.Statistics.Single().Rows.Select(row => row.RowId)));
    }

    [TestMethod]
    public void Save_DropRolledBack_KeepsEverything()
    {
        MemorySqliteFileStore files = StoreWithEverything();
        SqliteDatabaseFile database = Open(files);
        Array.ForEach(["BEGIN", "DROP TABLE t", "DROP TABLE u", "ROLLBACK"], sql => database.Session.Execute(sql));

        database.Save();

        SqliteDatabase saved = DatabaseFiles.Read(files.Files[Path]);
        Assert.HasCount(2, saved.Kept.Triggers);
        CollectionAssert.AreEqual(AllRows, RowsOf(saved));
    }

    /// <summary>Whatever step fails, the file keeps its triggers and statistics, and the next save still knows of them.</summary>
    [TestMethod]
    [DataRow(nameof(ISqliteFileStore.CreateNew))]
    [DataRow(nameof(ISqliteFileStore.FlushToDisk))]
    [DataRow(nameof(ISqliteFileStore.Move))]
    public void Save_FailsAfterADrop_LeavesTheFileAndCanBeTriedAgain(string step)
    {
        MemorySqliteFileStore files = StoreWithEverything();
        byte[] original = files.Files[Path];
        SqliteDatabaseFile database = Open(files);
        database.Session.Execute("DROP TABLE t");
        files.Before[step] = () => throw new IOException("There is not enough space on the disk.");
        Assert.ThrowsExactly<SqlException>(database.Save);
        Assert.AreSame(original, files.Files[Path]);
        Assert.IsEmpty(files.PathsExcept(Path));
        Assert.IsTrue(database.HoldsWhatADropRemoves);
        files.Before.Clear();

        database.Save();

        Assert.IsFalse(database.HoldsWhatADropRemoves);
        Assert.AreEqual("s", DatabaseFiles.Read(files.Files[Path]).Kept.Triggers.Single().Entry.Name);
    }

    /// <summary>A view that could not be loaded is not in the session, so its name was free there; SQLite would have said that it exists.</summary>
    [TestMethod]
    [DataRow("CREATE TABLE w(a)")]
    [DataRow("CREATE VIEW w AS SELECT 1")]
    [DataRow("CREATE INDEX w ON t(a)")]
    public void Save_NameOfAnUnloadedViewUsedSince_IsRefused(string statement)
    {
        byte[] original = new SqliteFileBuilder()
            .Table("t", "CREATE TABLE t(a)")
            .Schema("view", "w", "w", 0L, "CREATE VIEW w AS SELECT row_number() OVER () FROM t")
            .Build();
        MemorySqliteFileStore files = new() { Files = { [Path] = original } };

        SqlException error = Assert.ThrowsExactly<SqlException>(() => SaveAfter(files, statement));

        Assert.AreEqual("cannot save database /db/x.db: saving it would lose what Snip cannot write yet: view w", error.Message);
        Assert.AreSame(original, files.Files[Path]);
        Assert.IsEmpty(files.Changes);
    }

    /// <summary>csvsql --overwrite drops a table and makes it again. With the same rows only the trigger tells the file apart.</summary>
    [TestMethod]
    public void Close_TableDroppedAndMadeAgainTheSame_SavesWithoutItsTrigger()
    {
        MemorySqliteFileStore files = new()
        {
            Files =
            {
                [Path] = new SqliteFileBuilder()
                    .Table("t", "CREATE TABLE t(a)")
                    .Schema("trigger", "r", "t", 0L, OnT)
                    .Build(),
            },
        };
        DatabaseConnection connection = DatabaseConnection.Open("sqlite:///x.db", [], TimeProvider.System, files);
        connection.Execute("DROP TABLE t");
        connection.Execute("CREATE TABLE t(a)");

        connection.Close();

        Assert.IsEmpty(DatabaseFiles.Read(files.Files[Path]).Kept.Triggers);
        files.Changes.Clear();
        connection.Close();
        Assert.IsEmpty(files.Changes);
    }

    private static MemorySqliteFileStore StoreWithEverything(uint textEncoding = 1)
    {
        SqliteFileBuilder builder = new(4096, 0, textEncoding);
        int statistics = builder.AddLeaf(
            (1, builder.Record("t", "i", "3 1")),
            (2, builder.Record("t", "sqlite_autoindex_t_1", "3 1")),
            (5, builder.Record("u", "iu", "2 é")),
            (6, builder.Record("T", "I", null)),
            (7, builder.Record(null, null, new byte[] { 0, 255 })),
            (9, builder.Record("u")));
        builder.Schema("trigger", "r", "t", 0L, OnT)
            .Schema("table", "sqlite_stat1", "sqlite_stat1", (long)statistics, "CREATE TABLE sqlite_stat1(tbl,idx,stat)")
            .Table("t", "CREATE TABLE t(a UNIQUE)", [1L])
            .Schema("index", "i", "t", 0L, "CREATE INDEX i ON t(a)")
            .Table("u", "CREATE TABLE u(a)", [1L])
            .Schema("trigger", "s", "v", 0L, OnV)
            .Schema("view", "v", "v", 0L, "CREATE VIEW v AS SELECT a FROM t");
        return new MemorySqliteFileStore { Files = { [Path] = builder.Build() } };
    }

    private static string[] TriggersOf(SqliteDatabase database) =>
        [.. database.Kept.Triggers.Select(trigger => trigger.Entry).Select(entry => $"{entry.Name} {entry.TableName} {entry.RootPage} {entry.Sql}")];

    private static string[] RowsOf(SqliteDatabase database) =>
        [.. database.Kept.Statistics.Single().Rows.Select(row => FormattableString.Invariant($"{row.RowId}: {string.Join('|', row.Values.Select(DatabaseFiles.Show))}"))];

    private static SqliteDatabaseFile Open(MemorySqliteFileStore files) => SqliteDatabaseFile.Open("x.db", TimeProvider.System, files);

    private static void SaveAfter(MemorySqliteFileStore files, params string[] statements)
    {
        SqliteDatabaseFile database = Open(files);
        Array.ForEach(statements, statement => database.Session.Execute(statement));
        database.Session.Commit();
        database.Save();
    }
}
