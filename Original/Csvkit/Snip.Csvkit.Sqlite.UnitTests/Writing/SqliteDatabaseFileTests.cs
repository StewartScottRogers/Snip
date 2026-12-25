using Snip.Csvkit.Sql;
using Snip.Csvkit.Sqlite.UnitTests.Reading;
using Snip.Csvkit.Sqlite.Writing;
using static Snip.Csvkit.Sqlite.UnitTests.Writing.SqliteDatabaseWriterTests;

namespace Snip.Csvkit.Sqlite.UnitTests.Writing;

/// <summary>Opening and saving a database file, and what a save that fails leaves (ADR-0174).</summary>
[TestClass]
public sealed class SqliteDatabaseFileTests
{
    private const string Path = "/db/x.db";

    [TestMethod]
    public void Save_NoFileYet_CreatesOne()
    {
        MemorySqliteFileStore files = new();
        SqliteDatabaseFile database = Open(files);
        Run(database, "CREATE TABLE t(a)", "INSERT INTO t VALUES (1)");

        database.Save();

        CollectionAssert.AreEqual(new[] { "create TEMP", "flush content", "move TEMP /db/x.db" }, files.Changes);
        CollectionAssert.AreEqual(Listed(database.Session), Listed(Open(files).Session));
    }

    [TestMethod]
    public void Save_ExistingFile_ReplacesItWithTheSession()
    {
        MemorySqliteFileStore files = StoreWithTable();
        SqliteDatabaseFile database = Open(files);
        Run(database, "INSERT INTO t VALUES ('new')", "CREATE TABLE u(b)");

        database.Save();

        CollectionAssert.AreEqual(new[] { "create TEMP", "copy access /db/x.db TEMP", "flush content", "move TEMP /db/x.db replacing it" }, files.Changes);
        CollectionAssert.AreEqual(
            new[] { "table t t CREATE TABLE t(a)\n1: text:old\n2: text:new", "table u u CREATE TABLE u(b)" },
            Listed(Open(files).Session));
    }

    /// <summary>fileformat2.html 1.3: a rewrite keeps the page size, encoding, versions and ids, and counts a change.</summary>
    [TestMethod]
    public void Save_ExistingFile_KeepsItsSettings()
    {
        byte[] original = new SqliteFileBuilder(1024, 12, 2).Table("t", "CREATE TABLE t(a)", ["old"]).Build();
        original[63] = 77;
        original[68] = 0x80;
        MemorySqliteFileStore files = new() { Files = { [Path] = original } };
        SqliteDatabaseFile database = Open(files);

        database.Save();

        SqliteFileSettings before = SqliteFileSettings.KeptFrom(original);
        Assert.AreEqual(77u, before.UserVersion);
        Assert.AreEqual(0x80000000, before.ApplicationId);
        Assert.AreEqual(before with { ChangeCounter = 8, SchemaCookie = 1 }, SqliteFileSettings.KeptFrom(files.Files[Path]));
        CollectionAssert.AreEqual(Listed(database.Session), Listed(Open(files).Session));
    }

    [TestMethod]
    public void Save_EmptyFile_IsReplaced()
    {
        MemorySqliteFileStore files = new() { Files = { [Path] = [] } };
        SqliteDatabaseFile database = Open(files);
        Run(database, "CREATE TABLE t(a)");

        database.Save();

        Assert.HasCount(1, Open(files).Session.Catalogue.MainObjects);
    }

    [TestMethod]
    public void Save_Twice_SavesWhatCameBetween()
    {
        MemorySqliteFileStore files = new();
        SqliteDatabaseFile database = Open(files);
        Run(database, "CREATE TABLE t(a)");
        database.Save();
        Run(database, "INSERT INTO t VALUES (2)");

        database.Save();

        CollectionAssert.AreEqual(new[] { "table t t CREATE TABLE t(a)\n1: integer:2" }, Listed(Open(files).Session));
        Assert.AreEqual(2u, SqliteFileSettings.KeptFrom(files.Files[Path]).ChangeCounter);
    }

    /// <summary>Whatever step fails, the database is byte for byte what it was and nothing is left beside it.</summary>
    [TestMethod]
    [DataRow(nameof(ISqliteFileStore.OpenToReplace))]
    [DataRow(nameof(ISqliteFileStore.CreateNew))]
    [DataRow(nameof(ISqliteFileStore.CopyAccess))]
    [DataRow(nameof(ISqliteFileStore.FlushToDisk))]
    [DataRow(nameof(ISqliteFileStore.Move))]
    public void Save_StepFails_LeavesTheOriginalUntouched(string step)
    {
        MemorySqliteFileStore files = StoreWithTable();
        byte[] original = [.. files.Files[Path]];
        SqliteDatabaseFile database = Open(files);
        Run(database, "DELETE FROM t");
        files.Before[step] = () => throw new IOException("There is not enough space on the disk.");

        SqlException error = Assert.ThrowsExactly<SqlException>(database.Save);

        Assert.AreEqual("cannot save database /db/x.db: There is not enough space on the disk.", error.Message);
        CollectionAssert.AreEqual(original, files.Files[Path]);
        Assert.IsEmpty(files.PathsExcept(Path));
    }

    [TestMethod]
    public void Save_FailsThenIsTriedAgain_Saves()
    {
        MemorySqliteFileStore files = StoreWithTable();
        SqliteDatabaseFile database = Open(files);
        Run(database, "DELETE FROM t");
        files.Before["Move"] = () => throw new UnauthorizedAccessException("Access to the path is denied.");
        Assert.ThrowsExactly<SqlException>(database.Save);
        files.Before.Clear();

        database.Save();

        CollectionAssert.AreEqual(new[] { "table t t CREATE TABLE t(a)" }, Listed(Open(files).Session));
    }

    [TestMethod]
    public void Save_WhatNoFileCanHold_LeavesTheOriginalUntouched()
    {
        MemorySqliteFileStore files = StoreWithTable();
        byte[] original = [.. files.Files[Path]];
        SqliteDatabaseFile database = Open(files);
        database.Session.InsertRows(new(null, "t"), ["a"], [[Snip.Csvkit.Sql.Storage.SqlValue.FromText("\uD83D")]]);
        database.Session.Commit();

        SqlException error = Assert.ThrowsExactly<SqlException>(database.Save);

        Assert.AreEqual("cannot save database /db/x.db: cannot write table t: could not encode text as utf-8", error.Message);
        CollectionAssert.AreEqual(original, files.Files[Path]);
        Assert.IsEmpty(files.PathsExcept(Path));
    }

    /// <summary>The first error is the one told, not that of the clearing up after it.</summary>
    [TestMethod]
    [DataRow(typeof(IOException))]
    [DataRow(typeof(UnauthorizedAccessException))]
    public void Save_TemporaryFileCannotBeDeleted_TellsTheFirstError(Type deleteError)
    {
        MemorySqliteFileStore files = StoreWithTable();
        SqliteDatabaseFile database = Open(files);
        files.Before["Move"] = () => throw new IOException("first");
        files.Before["Delete"] = () => throw (deleteError == typeof(IOException) ? new IOException("second") : new UnauthorizedAccessException("second"));

        SqlException error = Assert.ThrowsExactly<SqlException>(database.Save);

        Assert.AreEqual("cannot save database /db/x.db: first", error.Message);
    }

    [TestMethod]
    public void Save_FileChangedSinceItWasRead_IsRefused()
    {
        MemorySqliteFileStore files = StoreWithTable();
        SqliteDatabaseFile database = Open(files);
        byte[] changed = new SqliteFileBuilder().Table("t", "CREATE TABLE t(a)", ["another program's"]).Build();
        files.Files[Path] = changed;

        SqlException error = Assert.ThrowsExactly<SqlException>(database.Save);

        Assert.AreEqual("cannot save database /db/x.db: another program has changed it since it was read", error.Message);
        Assert.AreSame(changed, files.Files[Path]);
        Assert.IsEmpty(files.Changes);
    }

    [TestMethod]
    public void Save_FileDeletedSinceItWasRead_IsRefused()
    {
        MemorySqliteFileStore files = StoreWithTable();
        SqliteDatabaseFile database = Open(files);
        files.Files.Clear();

        Assert.ThrowsExactly<SqlException>(database.Save);

        Assert.IsEmpty(files.Files);
    }

    [TestMethod]
    public void Save_FileMadeSinceThereWasNone_IsRefused()
    {
        MemorySqliteFileStore files = new();
        SqliteDatabaseFile database = Open(files);
        byte[] made = [1];
        files.Files[Path] = made;

        Assert.ThrowsExactly<SqlException>(database.Save);

        Assert.AreSame(made, files.Files[Path]);
    }

    /// <summary>The checks are made again once the new file is written, as that may take a while.</summary>
    [TestMethod]
    public void Save_FileChangedWhileTheNewOneWasWritten_IsRefused()
    {
        MemorySqliteFileStore files = StoreWithTable();
        SqliteDatabaseFile database = Open(files);
        byte[] changed = [2];
        files.Before["FlushToDisk"] = () => files.Files[Path] = changed;

        Assert.ThrowsExactly<SqlException>(database.Save);

        Assert.AreSame(changed, files.Files[Path]);
        Assert.IsEmpty(files.PathsExcept(Path));
    }

    [TestMethod]
    [DataRow("-journal")]
    [DataRow("-wal")]
    public void Save_UnfinishedTransactionBesideIt_IsRefused(string suffix)
    {
        MemorySqliteFileStore files = StoreWithTable();
        SqliteDatabaseFile database = Open(files);
        files.Files[Path + suffix] = [1];

        SqlException error = Assert.ThrowsExactly<SqlException>(database.Save);

        Assert.StartsWith("cannot save database /db/x.db: a ", error.Message);
        Assert.IsEmpty(files.Changes);
    }

    /// <summary>fileformat2.html 1.1: the journal would be rolled back into a new database of its name.</summary>
    [TestMethod]
    public void Open_UnfinishedTransactionBesideIt_IsRefusedEvenWithNoDatabase()
    {
        MemorySqliteFileStore files = new() { Files = { [Path + "-journal"] = [1] } };

        Assert.ThrowsExactly<SqlException>(() => Open(files));
    }

    /// <summary>The files beside it are looked for again once the database is read.</summary>
    [TestMethod]
    [DataRow("-journal")]
    [DataRow("-wal")]
    public void Open_TransactionBegunWhileItWasRead_IsRefused(string suffix)
    {
        MemorySqliteFileStore files = StoreWithTable();
        AfterTheDatabaseIsOpened(files, () => files.Files[Path + suffix] = [1]);

        SqlException error = Assert.ThrowsExactly<SqlException>(() => Open(files));

        Assert.Contains($"{Path}{suffix}, holds a transaction that is not finished", error.Message);
    }

    /// <summary>A transaction that began and ended meanwhile leaves no file, only other contents.</summary>
    [TestMethod]
    public void Open_ChangedWhileItWasRead_IsRefused()
    {
        MemorySqliteFileStore files = StoreWithTable();
        AfterTheDatabaseIsOpened(files, () => files.Files[Path][^1] ^= 1);

        SqlException error = Assert.ThrowsExactly<SqlException>(() => Open(files));

        Assert.AreEqual("another program changed the database while it was read", error.Message);
    }
    [TestMethod]
    public void Save_DamagedTriggersStatisticsOrViewsNotLoaded_IsRefused()
    {
        byte[] original = new SqliteFileBuilder()
            .Table("t", "CREATE TABLE t(a)", ["old"])
            .Schema("table", "sqlite_stat1", "sqlite_stat1", 99L, "CREATE TABLE sqlite_stat1(tbl,idx,stat)")
            .Schema("view", "v", "v", 0L, "CREATE VIEW v AS SELECT row_number() OVER () FROM t")
            .Schema("trigger", "r", "t", 0L, "CREATE TRIGGER r AFTER INSERT ON t BEGIN SELECT 1")
            .Build();
        MemorySqliteFileStore files = new() { Files = { [Path] = original } };
        SqliteDatabaseFile database = Open(files);

        SqlException error = Assert.ThrowsExactly<SqlException>(database.Save);

        Assert.AreEqual("cannot save database /db/x.db: saving it would lose what Snip cannot write yet: table sqlite_stat1, view v, trigger r", error.Message);
        Assert.AreSame(original, files.Files[Path]);
        Assert.IsEmpty(files.Changes);
    }

    /// <summary>A view a file holds is there, letter for letter, after the session has changed the file and it is saved.</summary>
    [TestMethod]
    [DataRow(1u)]
    [DataRow(2u)]
    public void Save_FileWithViews_KeepsTheirTextExactly(uint textEncoding)
    {
        const string text = "CREATE VIEW \"The Größe\" /* why */ (a,  'b c')\n\tAS  select A, [a]+1 From t -- the end";
        byte[] original = new SqliteFileBuilder(4096, 0, textEncoding)
            .Schema("view", "later", "later", 0L, "CREATE VIEW later AS SELECT * FROM \"The Größe\", missing")
            .Schema("view", "The Größe", "The Größe", 0L, text)
            .Table("t", "CREATE TABLE t(a)", [1L])
            .Build();
        MemorySqliteFileStore files = new() { Files = { [Path] = original } };
        SqliteDatabaseFile database = Open(files);

        Run(database, "INSERT INTO t VALUES (5)", "CREATE TABLE u(b)");
        database.Save();
        SqliteDatabaseFile saved = Open(files);

        CollectionAssert.AreEquivalent(
            new[]
            {
                "table t t CREATE TABLE t(a)\n1: integer:1\n2: integer:5",
                "table u u CREATE TABLE u(b)",
                "view later later CREATE VIEW later AS SELECT * FROM \"The Größe\", missing",
                "view The Größe The Größe " + text,
            },
            Listed(saved.Session));
        Assert.HasCount(2, saved.Session.Execute("SELECT \"b c\" FROM \"The Größe\"").Rows);
    }

    [TestMethod]
    public void Save_ViewMadeAndDropped_SavesTheChange()
    {
        MemorySqliteFileStore files = StoreWithTable();
        SqliteDatabaseFile database = Open(files);

        Run(database, "CREATE VIEW v AS SELECT a FROM t", "CREATE VIEW w AS SELECT 1", "DROP VIEW w", "CREATE TEMP VIEW x AS SELECT 1");
        database.Save();

        CollectionAssert.AreEqual(new[] { "table t t CREATE TABLE t(a)\n1: text:old", "view v v CREATE VIEW v AS SELECT a FROM t" }, Listed(Open(files).Session));
    }

    [TestMethod]
    public void Save_TransactionOpen_Throws()
    {
        MemorySqliteFileStore files = StoreWithTable();
        SqliteDatabaseFile database = Open(files);
        database.Session.Execute("DELETE FROM t");

        Assert.ThrowsExactly<InvalidOperationException>(database.Save);

        Assert.IsEmpty(files.Changes);
    }

    /// <summary>SQLite's text for a database it cannot open.</summary>
    [TestMethod]
    [DataRow(nameof(ISqliteFileStore.ResolvePath))]
    [DataRow(nameof(ISqliteFileStore.OpenRead))]
    public void Open_FileCannotBeOpened_IsSqlitesError(string step)
    {
        MemorySqliteFileStore files = new() { Before = { [step] = () => throw new UnauthorizedAccessException() } };
        Assert.AreEqual("unable to open database file", Assert.ThrowsExactly<SqlException>(() => Open(files)).Message);

        files.Before[step] = () => throw new DirectoryNotFoundException();
        Assert.AreEqual("unable to open database file", Assert.ThrowsExactly<SqlException>(() => Open(files)).Message);
    }

    [TestMethod]
    public void Open_NotADatabase_IsTheReadersError()
    {
        MemorySqliteFileStore files = new() { Files = { [Path] = "a,b\n1,2\n"u8.ToArray() } };

        Assert.AreEqual("file is not a database", Assert.ThrowsExactly<SqlException>(() => Open(files)).Message);
    }

    /// <summary>
    /// The writer needs every row's index entry. DELETE needs none, so it can take away the row that has none, and only then
    /// can the database be saved.
    /// </summary>
    [TestMethod]
    public void Save_UniqueIndexThatFailsForARow_LeavesTheFileUntilTheRowIsDeleted()
    {
        byte[] original = new SqliteFileBuilder()
            .Table("t", "CREATE TABLE t(a)", [1L], [long.MinValue], [2L])
            .Schema("index", "i", "t", 90L, "CREATE UNIQUE INDEX i ON t(abs(a))")
            .Build();
        MemorySqliteFileStore files = new() { Files = { [Path] = original } };
        SqliteDatabaseFile database = Open(files);
        Run(database, "DELETE FROM t WHERE a = 1");

        SqlException error = Assert.ThrowsExactly<SqlException>(database.Save);

        Assert.AreEqual("cannot save database /db/x.db: cannot write index i: integer overflow", error.Message);
        Assert.AreSame(original, files.Files[Path]);
        Assert.IsEmpty(files.PathsExcept(Path));
        Run(database, "DELETE FROM t WHERE a < 0");
        database.Save();
        CollectionAssert.AreEqual(
            new[] { "table t t CREATE TABLE t(a)\n3: integer:2", "index i t CREATE UNIQUE INDEX i ON t(abs(a))" },
            Listed(Open(files).Session));
    }

    [TestMethod]
    public void Save_AfterOneOfTwoRowsOfAKeyIsReplaced_KeepsTheOther()
    {
        MemorySqliteFileStore files = new()
        {
            Files = { [Path] = new SqliteFileBuilder().Table("t", "CREATE TABLE t(a UNIQUE, b)", [1L, "x"], [1L, "y"], [2L, "z"]).Build() },
        };
        SqliteDatabaseFile database = Open(files);
        Run(database, "INSERT OR REPLACE INTO t VALUES(1, 'r')");

        database.Save();

        StringAssert.EndsWith(Listed(Open(files).Session)[0], "\n1: integer:1|text:x\n3: integer:2|text:z\n4: integer:1|text:r");
    }

    private static MemorySqliteFileStore StoreWithTable() =>
        new() { Files = { [Path] = new SqliteFileBuilder().Table("t", "CREATE TABLE t(a)", ["old"]).Build() } };

    // The next file opened after the database is the journal, looked for again.
    private static void AfterTheDatabaseIsOpened(MemorySqliteFileStore files, Action change)
    {
        const int filesOpenedUpToTheDatabase = 5;
        int opened = 0;
        files.Before[nameof(ISqliteFileStore.OpenRead)] = () =>
        {
            if (++opened == filesOpenedUpToTheDatabase + 1)
            {
                change();
            }
        };
    }
    private static SqliteDatabaseFile Open(MemorySqliteFileStore files) => SqliteDatabaseFile.Open("x.db", TimeProvider.System, files);

    private static void Run(SqliteDatabaseFile database, params string[] statements)
    {
        Array.ForEach(statements, statement => database.Session.Execute(statement));
        database.Session.Commit();
    }
}
