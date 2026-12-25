using Snip.Csvkit.Sql;
using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Storage;
using Snip.Csvkit.Sqlite.Connections;
using Snip.Csvkit.Sqlite.Reading;
using Snip.Csvkit.Sqlite.UnitTests.Reading;
using Snip.Csvkit.Sqlite.Writing;

namespace Snip.Csvkit.Sqlite.UnitTests.Writing;

/// <summary>What a save does with the triggers and <c>sqlite_stat</c> tables of the file it replaces (ADR-0299, ADR-0311).</summary>
[TestClass]
public sealed class SqliteDatabaseFileKeptObjectsTests
{
    private const string Path = "/db/x.db";
    private const string OnT = "CREATE TRIGGER  r after insert on t -- why\nbegin insert into u values('é'); end";
    private const string OnV = "CREATE TRIGGER s INSTEAD OF INSERT ON v BEGIN SELECT 1; END";

    private const string OnC = "CREATE TRIGGER uo AFTER UPDATE OF b ON c BEGIN SELECT 1; END";
    private const string OnW = "CREATE TRIGGER wd AFTER DELETE ON w WHEN 0 BEGIN SELECT 1; END";

    private static readonly string[] AllTriggers = [$"text:r t 0 {OnT}", $"text:s v 0 {OnV}", $"text:uo c 0 {OnC}", $"text:wd w 0 {OnW}"];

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
        CollectionAssert.AreEqual(AllTriggers, TriggersOf(saved));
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

    /// <summary>The trigger's window function is outside the SQL Snip knows, so what it would do is not known: every write is refused.</summary>
    [TestMethod]
    [DataRow("INSERT INTO t VALUES (9)", "t", "r")]
    [DataRow("UPDATE t SET a = 1", "t", "r")]
    [DataRow("UPDATE t SET a = a", "t", "r")]
    [DataRow("DELETE FROM t", "t", "r")]
    [DataRow("REPLACE INTO t VALUES (1)", "t", "r")]
    [DataRow("INSERT INTO t VALUES (1) ON CONFLICT (a) DO UPDATE SET a = 5", "t", "r")]
    [DataRow("BEGIN; INSERT INTO u VALUES (5); SAVEPOINT p; INSERT INTO t VALUES (9)", "t", "r")]
    [DataRow("UPDATE c SET a = 5", "c", "far")]
    public void Execute_WriteToATableWithATriggerSnipCannotRun_IsRefusedAndTheFileUntouched(string statements, string table, string trigger)
    {
        MemorySqliteFileStore files = StoreWithTriggersSnipCannotRun();
        byte[] original = files.Files[Path];
        byte[] copy = [.. original];

        DatabaseConnection connection = DatabaseConnection.Open("sqlite:///x.db", [], TimeProvider.System, files);

        SqlException error = Assert.ThrowsExactly<SqlException>(() => Array.ForEach(statements.Split(';'), statement => connection.Session.Execute(statement)));
        connection.Close();

        Assert.AreEqual($"cannot write to table {table}: Snip does not run its trigger {trigger}", error.Message);
        Assert.AreSame(original, files.Files[Path]);
        CollectionAssert.AreEqual(copy, original);
        Assert.IsEmpty(files.Changes);
    }

    /// <summary>csvsql --insert goes this way.</summary>
    [TestMethod]
    public void InsertRows_IntoATableWithATriggerSnipCannotRun_IsRefusedUnlessThereIsNoRow()
    {
        MemorySqliteFileStore files = StoreWithTriggersSnipCannotRun();
        DatabaseConnection connection = DatabaseConnection.Open("sqlite:///x.db", [], TimeProvider.System, files);
        SqlQualifiedName table = new(null, "t");

        Assert.AreEqual(0, connection.Session.InsertRows(table, ["a"], []));
        SqlException error = Assert.ThrowsExactly<SqlException>(() => connection.Session.InsertRows(table, ["a"], [[SqlValue.FromInteger(9)]]));
        connection.Close();

        Assert.AreEqual("cannot write to table t: Snip does not run its trigger r", error.Message);
        Assert.IsEmpty(files.Changes);
    }

    /// <summary>What a file's triggers do is saved with the write that fired them, whichever way it came.</summary>
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Save_WriteFiredTheFilesTriggers_SavesWhatTheyDid(bool insertsRows)
    {
        MemorySqliteFileStore files = StoreWithEverything();
        SqliteDatabaseFile database = Open(files);
        database.Session.Execute("CREATE TRIGGER made INSTEAD OF INSERT ON v BEGIN INSERT INTO t VALUES (new.a); END");
        foreach (string name in new[] { "t", "v" })
        {
            _ = insertsRows
                ? database.Session.InsertRows(new SqlQualifiedName(null, name), ["a"], [[SqlValue.FromText(name)]])
                : database.Session.Execute($"INSERT INTO {name} VALUES ('{name}')").RowsAffected;
        }

        database.Session.Commit();
        database.Save();

        SqliteDatabase saved = DatabaseFiles.Read(files.Files[Path]);
        CollectionAssert.AreEqual(new[] { "integer:1", "text:t", "text:v" }, DatabaseFiles.Query(saved, "SELECT * FROM t"));
        CollectionAssert.AreEqual(new[] { "integer:1", "text:é", "text:é" }, DatabaseFiles.Query(saved, "SELECT * FROM u"));
        Assert.AreEqual("r s uo wd made", NamesOfTriggers(saved));
    }

    /// <summary>Neither a failed write, with what its triggers did, nor one undone keeps a later change to another table from being saved.</summary>
    [TestMethod]
    [DataRow("BEGIN; DROP TRIGGER r; INSERT INTO t VALUES (9); ROLLBACK")]
    [DataRow("SAVEPOINT p; DROP TRIGGER r; DELETE FROM t; ROLLBACK TO p; RELEASE p")]
    [DataRow("BEGIN; !INSERT INTO t VALUES (9), (1); ROLLBACK")]
    [DataRow("SAVEPOINT p; !INSERT INTO t VALUES (9), (1); ROLLBACK TO p; RELEASE p")]
    [DataRow("!INSERT INTO t VALUES (9), (1)")]
    public void Save_WriteToTheTriggersTableUndone_SavesALaterChangeToAnotherTable(string statements)
    {
        MemorySqliteFileStore files = StoreWithEverything();
        SqliteDatabaseFile database = Open(files);
        foreach (string statement in statements.Split("; "))
        {
            if (statement[0] == '!')
            {
                Assert.ThrowsExactly<SqlException>(() => database.Session.Execute(statement[1..]));
                continue;
            }

            database.Session.Execute(statement);
        }

        database.Session.Execute("INSERT INTO u VALUES (5)");
        database.Session.Commit();
        database.Save();

        SqliteDatabase saved = DatabaseFiles.Read(files.Files[Path]);
        CollectionAssert.AreEqual(AllTriggers, TriggersOf(saved));
        CollectionAssert.AreEqual(new[] { "integer:1" }, DatabaseFiles.Query(saved, "SELECT * FROM t"));
        CollectionAssert.AreEqual(new[] { "integer:1", "integer:5" }, DatabaseFiles.Query(saved, "SELECT * FROM u"));
    }

    [TestMethod]
    [DataRow("DROP TRIGGER r", "s uo wd")]
    [DataRow("DROP TRIGGER IF EXISTS main.R", "s uo wd")]
    [DataRow("DROP TRIGGER r; INSERT INTO t VALUES (9)", "s uo wd")]
    [DataRow("DROP TRIGGER \"s\"", "r uo wd")]
    [DataRow("BEGIN; DROP TRIGGER r; ROLLBACK", null)]
    [DataRow("BEGIN; DROP TRIGGER r", null, DisplayName = "Never committed")]
    [DataRow("SAVEPOINT p; DROP TRIGGER r; ROLLBACK TO p; RELEASE p", null)]
    [DataRow("DROP TRIGGER IF EXISTS nope", null)]
    public void Close_AfterDropTrigger_SavesTheFileWithoutIt(string statements, string? triggers)
    {
        MemorySqliteFileStore files = StoreWithEverything();
        DatabaseConnection connection = DatabaseConnection.Open("sqlite:///x.db", [], TimeProvider.System, files);
        Array.ForEach(statements.Split(';'), statement => connection.Session.Execute(statement));
        if (!statements.StartsWith("BEGIN", StringComparison.Ordinal))
        {
            connection.Session.Commit();
        }

        connection.Close();

        Assert.AreEqual(triggers is null, files.Changes.Count == 0);
        Assert.AreEqual(triggers ?? "r s uo wd", NamesOfTriggers(DatabaseFiles.Read(files.Files[Path])));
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

        CollectionAssert.AreEqual(AllTriggers, TriggersOf(DatabaseFiles.Read(files.Files[Path])));
    }

    /// <summary>
    /// Observed: DROP TABLE and DROP VIEW take the object's triggers, DROP TABLE the statistics of exactly its name, and DROP
    /// INDEX those of its own. An object made again under the name gets none of them back.
    /// </summary>
    [TestMethod]
    [DataRow("DROP TABLE t", "s uo wd", "5 6 7 9")]
    [DataRow("DROP TABLE t; CREATE TABLE t(a UNIQUE); CREATE INDEX i ON t(a); INSERT INTO t VALUES (1)", "s uo wd", "5 6 7 9")]
    [DataRow("DROP VIEW v; CREATE VIEW v AS SELECT a FROM t", "r uo wd", "1 2 5 6 7 9")]
    [DataRow("DROP INDEX i", "r s uo wd", "2 5 6 7 9")]
    [DataRow("DROP TABLE u; DROP TABLE t; DROP VIEW v", "uo wd", "6 7")]
    public void Save_AfterADrop_LeavesOutItsTriggersAndStatistics(string statements, string triggers, string rowIds)
    {
        MemorySqliteFileStore files = StoreWithEverything();

        SaveAfter(files, statements.Split(';'));

        SqliteDatabase saved = DatabaseFiles.Read(files.Files[Path]);
        Assert.IsEmpty(saved.NotLoaded);
        Assert.AreEqual(triggers, NamesOfTriggers(saved));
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
        CollectionAssert.AreEqual(AllTriggers, TriggersOf(saved));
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
        Assert.AreEqual("s uo wd", NamesOfTriggers(DatabaseFiles.Read(files.Files[Path])));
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

    /// <summary>csvsql --overwrite drops a table and makes it again. With the same rows only the trigger or the statistics tell the file apart.</summary>
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Close_TableDroppedAndMadeAgainTheSame_SavesWithoutItsTriggerAndStatistics(bool hasTrigger)
    {
        SqliteFileBuilder builder = new SqliteFileBuilder().Table("t", "CREATE TABLE t(a)");
        _ = hasTrigger
            ? builder.Schema("trigger", "r", "t", 0L, OnT)
            : builder.Table("sqlite_stat1", "CREATE TABLE sqlite_stat1(tbl,idx,stat)", ["t", null, "3"]);
        MemorySqliteFileStore files = new()
        {
            Files =
            {
                [Path] = builder.Build(),
            },
        };
        DatabaseConnection connection = DatabaseConnection.Open("sqlite:///x.db", [], TimeProvider.System, files);
        connection.Execute("DROP TABLE t");
        connection.Execute("CREATE TABLE t(a)");

        connection.Close();

        SqliteDatabase saved = DatabaseFiles.Read(files.Files[Path]);
        Assert.IsEmpty(DatabaseFiles.Triggers(saved));
        Assert.IsEmpty(saved.Kept.Statistics.SelectMany(table => table.Rows));
        files.Changes.Clear();
        connection.Close();
        Assert.IsEmpty(files.Changes);
    }

    private static MemorySqliteFileStore StoreWithTriggersSnipCannotRun() => new()
    {
        Files =
        {
            [Path] = new SqliteFileBuilder()
                .Table("t", "CREATE TABLE t(a UNIQUE)", [1L])
                .Table("u", "CREATE TABLE u(a)", [1L])
                .Table("c", "CREATE TABLE c(a, b)", [1L, 1L])
                .Schema("trigger", "r", "t", 0L, "CREATE TRIGGER r AFTER INSERT ON t BEGIN INSERT INTO u SELECT row_number() OVER (); END")
                .Schema("trigger", "far", "c", 0L, "CREATE TRIGGER far AFTER UPDATE OF b ON c BEGIN SELECT row_number() OVER (); END")
                .Build(),
        },
    };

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
            .Schema("view", "v", "v", 0L, "CREATE VIEW v AS SELECT a FROM t")
            .Table("c", "CREATE TABLE c(a, b)", [1L, 1L])
            .Table("w", "CREATE TABLE w(a)", [1L])
            .Schema("trigger", "uo", "c", 0L, OnC)
            .Schema("trigger", "wd", "w", 0L, OnW);
        return new MemorySqliteFileStore { Files = { [Path] = builder.Build() } };
    }

    private static string[] TriggersOf(SqliteDatabase database) =>
        DatabaseFiles.Query(database, "SELECT name || ' ' || tbl_name || ' ' || rootpage || ' ' || sql FROM sqlite_schema WHERE type = 'trigger'");

    private static string NamesOfTriggers(SqliteDatabase database) => string.Join(' ', DatabaseFiles.Triggers(database).Select(trigger => trigger.Name));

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
