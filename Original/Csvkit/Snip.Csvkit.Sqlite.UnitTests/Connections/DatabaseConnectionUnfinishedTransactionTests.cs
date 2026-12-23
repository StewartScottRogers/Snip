using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Sql;
using Snip.Csvkit.Sqlite.Connections;
using Snip.Csvkit.Sqlite.UnitTests.Reading;
using Snip.Csvkit.Sqlite.UnitTests.Writing;
using Snip.Csvkit.Sqlite.Writing;

namespace Snip.Csvkit.Sqlite.UnitTests.Connections;

/// <summary>
/// Connecting to a database with a <c>-journal</c> or <c>-wal</c> file beside it. "Documented" is sqlite.org's
/// <c>fileformat2.html</c>, <c>atomiccommit.html</c> or <c>howtocorrupt.html</c>; "observed" is the sqlite3 3.50.4 shell on
/// Windows, or the 3.46.1 library on Linux. Where SQLite ignores what Snip refuses, the test says so (ADR-0174).
/// </summary>
[TestClass]
public sealed class DatabaseConnectionUnfinishedTransactionTests
{
    // Where MemorySqliteFileStore puts the relative path x.db.
    private const string StoredPath = "/db/x.db";

    private const int OwnerMayReadAndWrite = 0x180;

    private static readonly byte[] Database = new SqliteFileBuilder().Table("t", "CREATE TABLE t(a)", ["old"]).Build();

    // The first 28 bytes sqlite3 3.50.4 wrote for a transaction of two pages: magic, page count, nonce, database size, sector and page size.
    private static readonly byte[] JournalHeader = Convert.FromHexString("D9D505F920A163D700000002AEAF6991000001200000020000001000");

    private string directory = string.Empty;

    [TestInitialize]
    public void MakeDirectory() => directory = Directory.CreateTempSubdirectory("snip-unfinished-").FullName;

    [TestCleanup]
    public void DeleteDirectory() => Directory.Delete(directory, recursive: true);

    [TestMethod]
    [DynamicData(nameof(UnfinishedFiles))]
    public void Open_UnfinishedTransactionBesideTheDatabase_IsRefusedAndNothingChanges(string reason, string suffix, byte[] content)
    {
        MemorySqliteFileStore files = new() { Files = { [StoredPath] = Database, [StoredPath + suffix] = content } };

        SqlException error = Assert.ThrowsExactly<SqlException>(() => Open("sqlite:///x.db", files), reason);

        Assert.Contains($" beside it, {StoredPath}{suffix}, holds a transaction that is not finished", error.Message);
        Assert.IsEmpty(files.Changes);
        Assert.AreSame(content, files.Files[StoredPath + suffix]);
    }

    /// <summary>
    /// Documented (<c>fileformat2.html</c> 3): cutting the journal to nothing or zeroing its header ends a transaction. Observed:
    /// the shell reads the database as it is beside each, and beside an empty <c>-wal</c> file.
    /// </summary>
    [TestMethod]
    [DataRow("-journal", 0)]
    [DataRow("-journal", 28)]
    [DataRow("-wal", 0)]
    public void OpenThenClose_FinishedTransactionsFileBesideTheDatabase_ReadsAndSavesAndKeepsIt(string suffix, int zeroes)
    {
        byte[] content = zeroes == 0 ? [] : [.. new byte[zeroes], .. Enumerable.Repeat((byte)7, 600)];
        MemorySqliteFileStore files = new() { Files = { [StoredPath] = Database, [StoredPath + suffix] = content } };
        DatabaseConnection connection = Open("sqlite:///x.db", files);
        Assert.AreEqual("old", connection.Execute("SELECT a FROM t").Rows[0][0].Text);
        connection.Execute("INSERT INTO t VALUES ('new')");
        connection.Session.Commit();

        connection.Close();

        Assert.HasCount(2, Open("sqlite:///x.db", files).Execute("SELECT a FROM t").Rows);
        Assert.AreSame(content, files.Files[StoredPath + suffix]);
    }

    [TestMethod]
    [DataRow("-journal")]
    [DataRow("-wal")]
    public void Close_TransactionBegunSinceOpening_SavesNothing(string suffix)
    {
        MemorySqliteFileStore files = new() { Files = { [StoredPath] = Database } };
        DatabaseConnection connection = Open("sqlite:///x.db", files);
        connection.Execute("DELETE FROM t");
        connection.Session.Commit();
        files.Files[StoredPath + suffix] = JournalHeader;

        Assert.ThrowsExactly<SqlException>(connection.Close);

        Assert.AreSame(Database, files.Files[StoredPath]);
        Assert.AreSame(JournalHeader, files.Files[StoredPath + suffix]);
        Assert.IsEmpty(files.Changes);
    }

    [TestMethod]
    [DataRow("sqlite://")]
    [DataRow("sqlite:///:memory:")]
    public void Open_DatabaseInMemory_LooksBesideNoFile(string url)
    {
        MemorySqliteFileStore files = new()
        {
            Before =
            {
                [nameof(ISqliteFileStore.ResolvePath)] = () => Assert.Fail("a path was looked up"),
                [nameof(ISqliteFileStore.OpenRead)] = () => Assert.Fail("a file was opened"),
            },
        };

        Open(url, files).Close();
    }

    /// <summary>
    /// Through a link SQLite looks beside the file it leads to on Linux and macOS (documented, <c>howtocorrupt.html</c> 2.6;
    /// observed on Linux) and beside the link itself on Windows (observed). Snip refuses either on every platform.
    /// </summary>
    [TestMethod]
    [DataRow("link.db-journal")]
    [DataRow("target.db-journal")]
    [DataRow("link.db-wal")]
    [DataRow("target.db-wal")]
    public void Open_ThroughASymbolicLink_LooksBesideTheLinkAndItsTarget(string name)
    {
        File.WriteAllBytes(At("target.db"), Database);
        File.CreateSymbolicLink(At("link.db"), "target.db");
        File.WriteAllBytes(At(name), JournalHeader);

        SqlException error = Assert.ThrowsExactly<SqlException>(() => OpenOnDisk("link.db"));

        Assert.Contains(name, error.Message);
        CollectionAssert.AreEqual(JournalHeader, File.ReadAllBytes(At(name)));
    }

    /// <summary>A link that leads nowhere: the new file would take the journal of either name.</summary>
    [TestMethod]
    public void Open_LinkToNoFileWithAJournalBesideTheLink_IsRefusedBeforeAFileIsMade()
    {
        File.CreateSymbolicLink(At("link.db"), "target.db");
        File.WriteAllBytes(At("link.db-journal"), JournalHeader);

        Assert.ThrowsExactly<SqlException>(() => OpenOnDisk("link.db"));

        Assert.IsFalse(File.Exists(At("target.db")));
    }

    /// <summary>Observed: the shell opened as CASE.db rolled back case.DB-JOURNAL into Case.db.</summary>
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Open_OnWindows_FindsAJournalWhoseNameDiffersInCase()
    {
        File.WriteAllBytes(At("Case.db"), Database);
        File.WriteAllBytes(At("case.DB-JOURNAL"), JournalHeader);

        Assert.ThrowsExactly<SqlException>(() => OpenOnDisk("CASE.db"));
    }

    /// <summary>Observed: a folder of the journal's name is ignored on Windows and is "disk I/O error" on Linux. Snip refuses both.</summary>
    [TestMethod]
    [DataRow("-journal")]
    [DataRow("-wal")]
    public void Open_FolderOfThatName_CannotBeOpened(string suffix)
    {
        File.WriteAllBytes(At("x.db"), Database);
        Directory.CreateDirectory(At("x.db" + suffix));

        RequireCannotOpen("x.db");
        Assert.IsTrue(Directory.Exists(At("x.db" + suffix)));
    }

    /// <summary>Observed, for a journal that may not be read: "unable to open database file".</summary>
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Open_OnWindows_JournalAnotherProgramLetsNobodyRead_CannotBeOpened()
    {
        File.WriteAllBytes(At("x.db"), Database);
        using FileStream held = new(At("x.db-journal"), FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None);

        RequireCannotOpen("x.db");
    }

    /// <summary>Observed, as a user without permission: "unable to open database file".</summary>
    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [UnsupportedOSPlatform("windows")]
    public void Open_OnUnix_JournalWithNoReadPermission_CannotBeOpened()
    {
        if (Environment.IsPrivilegedProcess)
        {
            Assert.Inconclusive("root may read every file");
        }

        File.WriteAllBytes(At("x.db"), Database);
        File.WriteAllBytes(At("x.db-journal"), JournalHeader);
        File.SetUnixFileMode(At("x.db-journal"), UnixFileMode.None);

        RequireCannotOpen("x.db");
    }

    /// <summary>Observed on Linux: SQLite waits for ever for a journal that is a pipe. Snip must not wait.</summary>
    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [Timeout(30_000)]
    [DataRow("x.db-journal", "x.db")]
    [DataRow("x.db-wal", "x.db")]
    [DataRow("pipe.db", "pipe.db")]
    [DataRow("pipe.db", "link.db")]
    public void Open_OnUnix_NamedPipe_CannotBeOpenedAndDoesNotWait(string pipe, string opened)
    {
        File.WriteAllBytes(At("x.db"), Database);
        File.CreateSymbolicLink(At("link.db"), "pipe.db");
        Assert.AreEqual(0, MakeNamedPipe(At(pipe), OwnerMayReadAndWrite));

        RequireCannotOpen(opened);
    }

    // Each is refused by Snip; the first text says what SQLite does with it.
    private static IEnumerable<object[]> UnfinishedFiles()
    {
        byte[] journal = [.. JournalHeader, .. new byte[484], .. Enumerable.Repeat((byte)7, 4104)];
        byte[] log = [.. Convert.FromHexString("377F0682002DE218"), .. new byte[24]];
        yield return ["documented and observed: hot, rolled back", "-journal", journal];
        yield return ["observed: ignored and deleted, its magic being wrong", "-journal", (byte[])[1, .. journal[1..]]];
        yield return ["observed: ignored and deleted, being cut short in its header", "-journal", journal[..10]];
        yield return ["observed: ignored and deleted, being cut short in its first page", "-journal", journal[..2000]];
        yield return ["observed: ignored and deleted, its page count being zero", "-journal", (byte[])[.. journal[..8], 0, 0, 0, 0, .. journal[12..]]];
        yield return ["documented, atomiccommit.html 4.2: hot only while the super-journal it names exists", "-journal", (byte[])[.. journal, .. "/db/x.db-mj00000001"u8]];
        yield return ["observed: a log with frames is read, even by a database in rollback mode", "-wal", (byte[])[.. log, .. new byte[4120]]];
        yield return ["observed: ignored and deleted, being a header alone", "-wal", log];
    }

    private string At(string name) => Path.Join(directory, name);

    private DatabaseConnection OpenOnDisk(string name) => Open($"sqlite:///{At(name)}", new DiskSqliteFileStore());

    private void RequireCannotOpen(string name)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => OpenOnDisk(name));
        Assert.StartsWith("(sqlite3.OperationalError) unable to open database file", error.Message);
    }

    private static DatabaseConnection Open(string url, ISqliteFileStore files) => DatabaseConnection.Open(url, [], TimeProvider.System, files);

    [DllImport("libSystem.Native", EntryPoint = "SystemNative_MkFifo")]
    private static extern int MakeNamedPipe([MarshalAs(UnmanagedType.LPUTF8Str)] string path, int mode);
}
