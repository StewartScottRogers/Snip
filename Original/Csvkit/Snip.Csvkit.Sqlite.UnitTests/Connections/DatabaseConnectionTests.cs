using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Sql;
using Snip.Csvkit.Sqlite.Connections;
using Snip.Csvkit.Sqlite.UnitTests.Reading;
using Snip.Csvkit.Sqlite.UnitTests.Writing;
using Snip.Csvkit.Sqlite.Writing;

namespace Snip.Csvkit.Sqlite.UnitTests.Connections;

/// <summary>Connecting by URL, and what is in the database file after closing.</summary>
[TestClass]
public sealed class DatabaseConnectionTests
{
    // Where MemorySqliteFileStore puts the relative path x.db.
    private const string StoredPath = "/db/x.db";

    [TestMethod]
    [DataRow("sqlite://")]
    [DataRow("sqlite:///:memory:")]
    public void Close_DatabaseInMemory_TouchesNoFile(string url)
    {
        MemorySqliteFileStore files = new();
        DatabaseConnection connection = Open(url, files);
        connection.Session.Execute("CREATE TABLE t(a)");

        connection.Close();

        Assert.IsEmpty(files.Files);
        Assert.IsEmpty(files.Changes);
    }

    /// <summary>pysqlite.py: three slashes and a relative path, or a fourth that begins an absolute one.</summary>
    [TestMethod]
    [DataRow("sqlite:///x.db", "/db/x.db")]
    [DataRow("sqlite:///dir/x.db", "/db/dir/x.db")]
    [DataRow("sqlite:////dir/x.db", "/db//dir/x.db")]
    public void Close_FileChanged_SavesItAtTheUrlsPath(string url, string storedPath)
    {
        MemorySqliteFileStore files = new();
        DatabaseConnection connection = Open(url, files);
        connection.Session.Execute("CREATE TABLE t(a)");
        connection.Session.Execute("INSERT INTO t VALUES (1)");
        connection.Session.Commit();

        connection.Close();

        CollectionAssert.AreEqual(new[] { storedPath }, files.Files.Keys.ToArray());
        Assert.AreEqual(1L, Open(url, files).Session.Execute("SELECT a FROM t").Rows[0][0].Integer);
    }

    [TestMethod]
    public void Open_ThenClose_OnDisk_TakesRelativeAndAbsolutePaths()
    {
        // Under the current directory, so that a relative path leads there on every platform.
        DirectoryInfo directory = Directory.CreateDirectory(Path.GetFullPath($"snip-connection-{Guid.NewGuid():N}"));
        try
        {
            string path = Path.Join(directory.FullName, "x.db");
            DiskSqliteFileStore files = new();
            DatabaseConnection relative = Open($"sqlite:///{directory.Name}/x.db", files);
            relative.Session.Execute("CREATE TABLE t(a)");
            relative.Close();

            // On Linux and macOS the path's own slash is the fourth.
            DatabaseConnection absolute = Open($"sqlite:///{path}", files);

            Assert.IsEmpty(absolute.Session.Execute("SELECT * FROM t").Rows);
            CollectionAssert.AreEqual(new[] { path }, Directory.GetFiles(directory.FullName));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>docs.python.org/3.14/library/sqlite3.html: <c>connect</c> implicitly creates a database file that does not exist.</summary>
    [TestMethod]
    public void Open_NoFile_CreatesAnEmptyOne()
    {
        MemorySqliteFileStore files = new();

        Open("sqlite:///x.db", files).Close();

        Assert.IsEmpty(files.Files[StoredPath]);
        CollectionAssert.AreEqual(new[] { "create /db/x.db" }, files.Changes);
    }

    [TestMethod]
    public void Close_AfterAQuery_WritesNothingEvenWithATrigger()
    {
        MemorySqliteFileStore files = StoreWithTrigger();
        DatabaseConnection connection = Open("sqlite:///x.db", files);
        Assert.HasCount(1, connection.Session.Execute("SELECT * FROM t").Rows);

        connection.Close();

        Assert.IsEmpty(files.Changes);
    }

    [TestMethod]
    public void Close_FileWithAView_SavesOnlyAChangeAndKeepsTheView()
    {
        const string view = "CREATE VIEW v AS SELECT  a FROM t -- kept";
        MemorySqliteFileStore files = new()
        {
            Files = { [StoredPath] = new SqliteFileBuilder().Table("t", "CREATE TABLE t(a)", ["old"]).Schema("view", "v", "v", 0L, view).Build() },
        };

        DatabaseConnection query = Open("sqlite:///x.db", files);
        Assert.HasCount(1, query.Session.Execute("SELECT * FROM v").Rows);
        query.Close();
        Assert.IsEmpty(files.Changes);

        DatabaseConnection change = Open("sqlite:///x.db", files);
        change.Session.Execute("INSERT INTO t VALUES ('new')");
        change.Session.Commit();
        change.Close();

        DatabaseConnection saved = Open("sqlite:///x.db", files);
        Assert.HasCount(2, saved.Session.Execute("SELECT * FROM v").Rows);
        Assert.AreEqual(view, saved.Session.Execute("SELECT sql FROM sqlite_schema WHERE type = 'view'").Rows[0][0].Text);
    }

    [TestMethod]
    public void Close_ChangeThatCannotBeSaved_Throws()
    {
        MemorySqliteFileStore files = new()
        {
            Files =
            {
                [StoredPath] = new SqliteFileBuilder()
                    .Table("t", "CREATE TABLE t(a)", ["old"])
                    .Schema("trigger", "r\u001b", "t", 0L, "CREATE TRIGGER r AFTER INSERT ON t BEGIN SELECT 1; END")
                    .Build(),
            },
        };
        byte[] original = files.Files[StoredPath];
        DatabaseConnection connection = Open("sqlite:///x.db", files);
        connection.Session.Execute("DELETE FROM t");
        connection.Session.Commit();

        SqlException error = Assert.ThrowsExactly<SqlException>(connection.Close);

        Assert.AreEqual("cannot save database /db/x.db: saving it would lose what Snip cannot write yet: trigger r\\u001B", error.Message);
        Assert.AreSame(original, files.Files[StoredPath]);
        Assert.ThrowsExactly<SqlException>(connection.Close);
    }

    /// <summary>ADR-0171: CREATE is committed at once, and the INSERT waits for a commit that sql2csv never makes.</summary>
    [TestMethod]
    public void Close_TransactionOpen_KeepsOnlyWhatIsCommitted()
    {
        MemorySqliteFileStore files = new();
        DatabaseConnection connection = Open("sqlite:///x.db", files);
        connection.Session.Execute("CREATE TABLE t(a)");
        connection.Session.Execute("INSERT INTO t VALUES (1)");

        connection.Close();

        Assert.IsEmpty(Open("sqlite:///x.db", files).Session.Execute("SELECT * FROM t").Rows);
    }

    [TestMethod]
    public void Close_Twice_SavesOnce()
    {
        MemorySqliteFileStore files = new();
        DatabaseConnection connection = Open("sqlite:///x.db", files);
        connection.Session.Execute("CREATE TABLE t(a)");
        connection.Close();
        files.Changes.Clear();

        connection.Close();

        Assert.IsEmpty(files.Changes);
    }

    /// <summary>exc.py lines 846 (the code) and <c>StatementError._sql_message</c>, with no statement.</summary>
    [TestMethod]
    [DataRow(typeof(DirectoryNotFoundException))]
    [DataRow(typeof(UnauthorizedAccessException))]
    [DataRow(typeof(ArgumentException))]
    public void Open_FileCannotBeOpened_IsSqlalchemysOperationalError(Type cause)
    {
        MemorySqliteFileStore files = new() { Before = { [nameof(ISqliteFileStore.CreateNew)] = () => throw (Exception)Activator.CreateInstance(cause)! } };

        PythonException error = Assert.ThrowsExactly<PythonException>(() => Open("sqlite:///x.db", files));

        Assert.AreEqual("OperationalError", error.TypeName);
        Assert.AreEqual("(sqlite3.OperationalError) unable to open database file\n(Background on this error at: https://sqlalche.me/e/21/e3q8)", error.Message);
    }

    /// <summary>The file is there when it is looked for, and cannot be read when it is opened.</summary>
    [TestMethod]
    public void Open_FileCannotBeRead_IsSqlalchemysOperationalError()
    {
        MemorySqliteFileStore files = StoreWithTrigger();
        int reads = 0;
        files.Before[nameof(ISqliteFileStore.OpenRead)] = () =>
        {
            if (++reads > 1)
            {
                throw new IOException();
            }
        };

        Assert.AreEqual("OperationalError", Assert.ThrowsExactly<PythonException>(() => Open("sqlite:///x.db", files)).TypeName);
    }

    [TestMethod]
    public void Open_NotADatabase_IsSqlitesError()
    {
        MemorySqliteFileStore files = new() { Files = { [StoredPath] = "a,b\n1,2\n"u8.ToArray() } };

        Assert.AreEqual("file is not a database", Assert.ThrowsExactly<SqlException>(() => Open("sqlite:///x.db", files)).Message);
    }

    [TestMethod]
    public void Open_JournalWithNoDatabase_IsRefusedBeforeAFileIsMade()
    {
        MemorySqliteFileStore files = new() { Files = { [StoredPath + "-journal"] = [1] } };

        Assert.ThrowsExactly<SqlException>(() => Open("sqlite:///x.db", files));

        Assert.IsEmpty(files.Changes);
    }

    /// <summary>csvkit 2.2.0 sql2csv.py lines 60-68 raise it, and cli.py line 348 prints it.</summary>
    [TestMethod]
    public void Open_AnotherDatabase_EndsInCsvkitsErrorLineAndExitOne()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => Open("postgresql://host/db", new MemorySqliteFileStore()));
        using StringWriter standardError = new();

        int exitCode = CsvkitExceptionHandler.Report(error, false, "utf-8", standardError);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual($"ImportError: {DatabaseDialects.MissingDriver}\n", standardError.ToString());
    }

    [TestMethod]
    [DataRow("postgresql://bob:secret@host/db", "ImportError")]
    [DataRow("postgres://bob:secret@host/db", "NoSuchModuleError")]
    [DataRow("sqlite://bob:secret@host/x.db", "ArgumentError")]
    [DataRow("bob:secret@host", "ArgumentError")]
    [DataRow("mysql://bob:secret@host:port/db", "ValueError")]
    public void Open_UrlWithAPassword_NeverShowsIt(string url, string type)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => Open(url, new MemorySqliteFileStore()));

        Assert.AreEqual(type, error.TypeName);
        Assert.DoesNotContain("secret", error.ToString());
    }

    [TestMethod]
    [DataRow("thick_mode", "True", "TypeError")]
    [DataRow("isolation_level", "none", "ArgumentError")]
    [DataRow("isolation_level", "READ UNCOMMITTED", "SyntaxError")]
    public void Open_EngineOptionThatIsNotValid_IsRefused(string name, string value, string type)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => Open("sqlite://", new MemorySqliteFileStore(), KeyValuePair.Create(name, value)));

        Assert.AreEqual(type, error.TypeName);
    }

    private static MemorySqliteFileStore StoreWithTrigger() => new()
    {
        Files =
        {
            [StoredPath] = new SqliteFileBuilder()
                .Table("t", "CREATE TABLE t(a)", ["old"])
                .Schema("trigger", "r", "t", 0L, "CREATE TRIGGER r AFTER INSERT ON t BEGIN SELECT 1; END")
                .Build(),
        },
    };

    private static DatabaseConnection Open(string url, ISqliteFileStore files, params KeyValuePair<string, string>[] engineOptions) =>
        DatabaseConnection.Open(url, engineOptions, TimeProvider.System, files);
}
