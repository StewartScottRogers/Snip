using Snip.Csvkit.Arguments.Input;
using Snip.Csvkit.Csvsql.Execution;
using Snip.Csvkit.Sqlite.UnitTests.Reading;
using Snip.Csvkit.Sqlite.UnitTests.Writing;

namespace Snip.Csvkit.Csvsql.UnitTests.Execution;

/// <summary>
/// csvsql with a connection, pinned from csvkit 2.2.0's <c>csvkit/utilities/csvsql.py</c> (line numbers below), its
/// <c>tests/test_utilities/test_csvsql.py</c> and SQLAlchemy 2.1.10's error text, as no csvkit binary runs in a lane
/// (ADR-0066). What a failed run leaves in the file follows from line 267, the only commit, and from CPython's
/// <c>sqlite3</c>, which commits a CREATE or DROP by itself while no row has been inserted (ADR-0171).
/// </summary>
[TestClass]
public sealed class DatabaseConnectionRunnerTests
{
    private const string Dummy = "a,b,c\n1,2,3\n";
    private const string OperationalErrorLink = "\n(Background on this error at: https://sqlalche.me/e/21/e3q8)\n";
    private const string IntegrityErrorLink = "\n(Background on this error at: https://sqlalche.me/e/21/gkpj)\n";

    [TestMethod]
    public void Run_Query_PrintsTheTypedValues()
    {
        using CsvsqlDatabase database = new();
        string csv = database.Write("t.csv", "id,name,day,ok\n1.5,Ann,2020-01-02,True\n2,\"B, C\",,False\n3,\u00e9,2021-03-04,\n");

        Assert.AreEqual(
            (0, "id,name,day,ok\n1.5,Ann,2020-01-02,1\n2.0,\"B, C\",,0\n3.0,\u00e9,2021-03-04,\n", string.Empty),
            CsvsqlDatabase.Run("--query", "select * from t", csv));
    }

    /// <summary>Line 262: <c>**self.writer_kwargs</c>.</summary>
    [TestMethod]
    public void Run_LineNumbers_NumbersTheResult()
    {
        using CsvsqlDatabase database = new();

        Assert.AreEqual((0, "line_number,b\n1,2.0\n", string.Empty), CsvsqlDatabase.Run("-l", "--query", "select b from t", database.Write("t.csv", Dummy)));
    }

    /// <summary>test_csvsql.py, test_query_update: a statement that returns no rows prints nothing.</summary>
    [TestMethod]
    public void Run_QueryWithoutRows_PrintsNothing()
    {
        using CsvsqlDatabase database = new();

        Assert.AreEqual((0, string.Empty, string.Empty), CsvsqlDatabase.Run("--query", "UPDATE t SET a=10 WHERE a=1", "--no-inference", database.Write("t.csv", Dummy)));
    }

    [TestMethod]
    public void Run_SeveralQueries_RunAllAndPrintTheLastResult()
    {
        using CsvsqlDatabase database = new();

        Assert.AreEqual(
            (0, "n\n3\n", string.Empty),
            CsvsqlDatabase.Run("--query", "select 1; insert into t values (0, 5, 6);\n ", "--query", "insert into t values (0, 7, 8); select count(*) as n from t; ", database.Write("t.csv", Dummy)));
    }

    [TestMethod]
    public void Run_SqlDelimiter_SplitsEveryOptionsStatements()
    {
        using CsvsqlDatabase database = new();

        database.Load("--insert", "--sql-delimiter", "GO", "--before-insert", "create table u(x)GOinsert into u values(';')", "--after-insert", "insert into u values(2)GOinsert into u values(3)", database.Write("t.csv", Dummy));

        Assert.AreEqual((0, "x\n;\n2\n3\n", string.Empty), database.RunOnFile("--sql-delimiter", "GO", "--query", "select 1GOselect * from u", database.Write("empty.csv", "a,b\n")));
    }

    [TestMethod]
    [DataRow("--query", "select 1")]
    [DataRow("--before-insert", "select 1")]
    [DataRow("--after-insert", "select 1")]
    public void Run_EmptySqlDelimiter_IsPythonsValueError(string option, string value)
    {
        using CsvsqlDatabase database = new();

        Assert.AreEqual((1, string.Empty, "ValueError: empty separator\n"), database.RunOnFile("--insert", "--sql-delimiter", "", option, value, database.Write("t.csv", Dummy)));
    }

    /// <summary>Lines 254-261: <c>rows</c> is still None. The inserted rows are not committed, and the CREATE already is.</summary>
    [TestMethod]
    [DataRow("")]
    [DataRow(" ; \n;")]
    public void Run_BlankQuery_IsPythonsAttributeErrorAndUndoesTheInsert(string query)
    {
        using CsvsqlDatabase database = new();

        Assert.AreEqual((1, string.Empty, "AttributeError: 'NoneType' object has no attribute 'returns_rows'\n"), database.RunOnFile("--insert", "--query", query, database.Write("t.csv", Dummy)));

        CollectionAssert.AreEqual(new[] { "t" }, database.Tables());
        Assert.IsEmpty(database.Rows("select * from t"));
    }

    [TestMethod]
    public void Run_QueryNamesAFile_RunsItsTextAndEveryTextElseIsSql()
    {
        using CsvsqlDatabase database = new();
        string csv = database.Write("t.csv", Dummy);

        Assert.AreEqual((0, "s\n\"\u00e9\nx\"\n", string.Empty), CsvsqlDatabase.Run("--query", database.Write("q.sql", "select 1;\r\nselect '\u00e9\rx' as s;\r\n"), csv));
        Assert.AreEqual((0, "1\n1\n", string.Empty), CsvsqlDatabase.Run("--query", "select 1", csv));
        StringAssert.StartsWith(CsvsqlDatabase.Run("--query", database.PathOf("missing.sql"), csv).Error, "OperationalError: (sqlite3.OperationalError) ");
    }

    /// <summary>Text no system takes for a path is SQL: a name with characters Windows refuses, or one that is too long.</summary>
    [TestMethod]
    public void Run_QueryThatIsNoPath_RunsAsSql()
    {
        using CsvsqlDatabase database = new();
        string csv = database.Write("t.csv", Dummy);

        Assert.AreEqual((0, "s\n<*?>\n", string.Empty), CsvsqlDatabase.Run("--query", "select\t'<*?>'\nas s", csv));
        Assert.AreEqual((0, "s\n1\n", string.Empty), CsvsqlDatabase.Run("--query", $"select 1 as s -- {new string('a', 40000)}", csv));
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Run_QueryNamesADirectoryOnWindows_IsPythonsPermissionError() => AssertQueryDirectoryRaises("PermissionError: [Errno 13] Permission denied");

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Run_QueryNamesADirectoryOffWindows_IsPythonsIsADirectoryError() => AssertQueryDirectoryRaises("IsADirectoryError: [Errno 21] Is a directory");

    /// <summary>Line 248: <c>os.path.exists</c> finds the file, so <c>open</c>'s error ends the run and its name never runs as SQL.</summary>
    [TestMethod]
    [DataRow(unchecked((int)0x80070020), "PermissionError: [Errno 13] Permission denied", DisplayName = "ERROR_SHARING_VIOLATION")]
    [DataRow(unchecked((int)0x80070004), "OSError: [Errno 24] Too many open files", DisplayName = "ERROR_TOO_MANY_OPEN_FILES")]
    public void Run_QueryFileTheSystemCannotOpen_IsPythonsError(int hresult, string expected)
    {
        using CsvsqlDatabase database = new();
        string query = database.Write("q.sql", "select 1");

        AssertQueryFileRaises(database, query, new IOException("The system's text", hresult), expected);
    }

    [TestMethod]
    public void Run_QueryFileThatMayNotBeRead_IsPythonsPermissionError()
    {
        using CsvsqlDatabase database = new();
        string query = database.Write("q.sql", "select 1");

        AssertQueryFileRaises(database, query, new UnauthorizedAccessException(), "PermissionError: [Errno 13] Permission denied");
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Run_QueryFileLockedOnWindows_IsPythonsPermissionError()
    {
        using CsvsqlDatabase database = new();
        string query = database.Write("q.sql", "select 1");
        using FileStream locked = new(query, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        Assert.AreEqual((1, string.Empty, $"PermissionError: [Errno 13] Permission denied: {PythonStrings.Repr(query)}\n"), CsvsqlDatabase.Run("--query", query, database.Write("t.csv", Dummy)));
    }

    /// <summary>A link to a missing file: .NET's <see cref="Path.Exists"/> finds the link, <c>os.path.exists</c> does not.</summary>
    [TestMethod]
    public void Run_QueryNameThatExistsButOpensNoFile_RunsAsSql()
    {
        using CsvsqlDatabase database = new();
        string link = database.Write("link.sql", string.Empty);

        (int exitCode, _, string error) = RunRefusing(database, link, new FileNotFoundException());

        StringAssert.StartsWith(error, "OperationalError: (sqlite3.OperationalError) ");
        Assert.AreEqual(1, exitCode);
    }

    /// <summary><c>os.path.exists</c> finds nothing behind a file, so the text is SQL, as csvkit 2.2.0 answers on Linux.</summary>
    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Run_QueryPathThroughAFileOffWindows_RunsAsSql()
    {
        using CsvsqlDatabase database = new();
        string csv = database.Write("t.csv", Dummy);
        string query = database.Write("q.sql", "select 1") + "/../q.sql";

        (int exitCode, string output, string error) = CsvsqlDatabase.RunOpening(PythonFileOpening.OpenForReading, "--query", query, csv);

        Assert.AreEqual((1, string.Empty), (exitCode, output));
        StringAssert.StartsWith(error, "OperationalError: (sqlite3.OperationalError) ");
    }

    private static void AssertQueryDirectoryRaises(string expected)
    {
        using CsvsqlDatabase database = new();
        string directory = Path.GetDirectoryName(database.DatabasePath)!;

        string csv = database.Write("t.csv", Dummy);

        Assert.AreEqual((1, string.Empty, $"{expected}: {PythonStrings.Repr(directory)}\n"), CsvsqlDatabase.Run("--query", directory, csv));
        Assert.AreEqual((1, string.Empty, $"{expected}: {PythonStrings.Repr(directory + "/")}\n"), CsvsqlDatabase.Run("--query", directory + "/", csv));
    }

    private static void AssertQueryFileRaises(CsvsqlDatabase database, string query, Exception refusal, string expected) =>
        Assert.AreEqual((1, string.Empty, $"{expected}: {PythonStrings.Repr(query)}\n"), RunRefusing(database, query, refusal));

    /// <summary>Runs <c>--query</c> where opening <paramref name="query"/> throws <paramref name="refusal"/>.</summary>
    private static (int ExitCode, string Output, string Error) RunRefusing(CsvsqlDatabase database, string query, Exception refusal) =>
        CsvsqlDatabase.RunOpening(path => path == query ? throw refusal : File.OpenRead(path), "--query", query, database.Write("t.csv", Dummy));

    [TestMethod]
    public void Run_InsertThroughTheFileSeam_SavesTheTable()
    {
        using CsvsqlDatabase csv = new();
        MemorySqliteFileStore files = new();

        Assert.AreEqual((0, string.Empty, string.Empty), CsvsqlDatabase.Run(files, "--db", "sqlite:///x.db", "--insert", csv.Write("t.csv", Dummy)));

        CollectionAssert.AreEqual(new[] { "/db/x.db" }, files.Files.Keys.ToArray());
        CollectionAssert.AreEqual(new[] { "1|2.0|3.0" }, CsvsqlDatabase.Rows(files, "sqlite:///x.db", "select * from t"));
    }

    /// <summary>Lines 212-218: without --insert the table is created and left empty.</summary>
    [TestMethod]
    public void Run_DbWithoutInsert_CreatesTheTableOnly()
    {
        using CsvsqlDatabase database = new();

        database.Load(database.Write("t.csv", Dummy));

        Assert.IsEmpty(database.Rows("select * from t"));
    }

    /// <summary>test_csvsql.py, test_before_after_insert.</summary>
    [TestMethod]
    public void Run_BeforeAndAfterInsert_RunAroundEachTable()
    {
        using CsvsqlDatabase database = new();

        database.Load("--insert", database.Write("dummy.csv", Dummy), "--before-insert", "SELECT 1; CREATE TABLE foobar (date DATE)", "--after-insert", "INSERT INTO dummy VALUES (0, 5, 6);");

        Assert.IsEmpty(database.Rows("SELECT * FROM foobar"));
        CollectionAssert.AreEqual(new[] { "1|2.0|3.0", "0|5.0|6.0" }, database.Rows("SELECT * FROM dummy"));
    }

    /// <summary>Line 206, <c>if table:</c>: an input with no rows makes no table and runs no statement.</summary>
    [TestMethod]
    [DataRow("")]
    [DataRow("a,b\n")]
    public void Run_InputWithoutRows_RunsNothingForIt(string csv)
    {
        using CsvsqlDatabase database = new();

        (int exitCode, _, _) = database.RunOnFile("--insert", "--before-insert", "not sql", "--after-insert", "not sql", database.Write("t.csv", csv));

        Assert.AreEqual(0, exitCode);
        Assert.IsEmpty(database.Bytes);
    }

    /// <summary>test_csvsql.py, test_no_prefix_unique_constraint and test_prefix_unique_constraint.</summary>
    [TestMethod]
    public void Run_Prefix_GoesIntoTheInsert()
    {
        using CsvsqlDatabase database = new();
        database.Load("--insert", "--unique-constraint", "a", database.Write("t.csv", Dummy));
        string more = database.Write("more.csv", "a,b,c\n1,8,9\n0,5,6\n");
        byte[] before = database.Bytes;

        Assert.AreEqual(
            (1, string.Empty, "IntegrityError: (sqlite3.IntegrityError) UNIQUE constraint failed: t.a\n[SQL: INSERT INTO t (a, b, c) VALUES (?, ?, ?)]\n[parameters: [(1, 8.0, 9.0), (0, 5.0, 6.0)]]" + IntegrityErrorLink),
            database.RunOnFile("--insert", "--no-create", "--tables", "t", more));
        CollectionAssert.AreEqual(before, database.Bytes);

        database.Load("--insert", "--no-create", "--tables", "t", "--prefix", "OR IGNORE", more);
        CollectionAssert.AreEqual(new[] { "1|2.0|3.0", "0|5.0|6.0" }, database.Rows("select * from t"));
    }

    /// <summary>A chunk that fails undoes the chunks before it, the rows of an earlier input included.</summary>
    [TestMethod]
    public void Run_InsertFailsHalfway_LeavesTheFileByteForByte()
    {
        using CsvsqlDatabase database = new();
        database.Load("--insert", "--tables", "t,u", "--unique-constraint", "id", database.Write("t.csv", "id,v\n7,keep\n"), database.Write("u.csv", "id,v\n8,keep\n"));
        byte[] before = database.Bytes;

        (int exitCode, _, string error) = database.RunOnFile("--insert", "--no-create", "--chunk-size", "1", "--tables", "t,u", database.Write("good.csv", "id,v\n4,x\n"), database.Write("bad.csv", "id,v\n4,x\n5,y\n5,z\n"));

        Assert.AreEqual("IntegrityError: (sqlite3.IntegrityError) UNIQUE constraint failed: u.id\n[SQL: INSERT INTO u (id, v) VALUES (?, ?)]\n[parameters: (5.0, 'z')]" + IntegrityErrorLink, error);
        Assert.AreEqual(1, exitCode);
        CollectionAssert.AreEqual(before, database.Bytes);
        Assert.HasCount(1, Directory.GetFiles(Path.GetDirectoryName(database.DatabasePath)!, "x.db*"));
    }

    [TestMethod]
    [DataRow("2")]
    [DataRow("0")]
    public void Run_ChunkSize_IsGivenToTheInsert(string size)
    {
        using CsvsqlDatabase database = new();

        (int exitCode, _, string error) = database.RunOnFile("--insert", "--chunk-size", size, database.Write("t.csv", "a,b\n4,x\n5,y\n6,z\n"));

        // agate-sql divides by it, and 0 is not None (agatesql/table.py lines 294-303).
        Assert.AreEqual(size == "0" ? "ZeroDivisionError: division by zero\n" : string.Empty, error);
        Assert.AreEqual(size == "0" ? 1 : 0, exitCode);
        Assert.HasCount(size == "0" ? 0 : 3, database.Rows("select * from t"));
    }

    [TestMethod]
    public void Run_QueryFailsAfterTheInsert_KeepsTheEmptyTableOnly()
    {
        using CsvsqlDatabase database = new();

        Assert.AreEqual(
            (1, string.Empty, "OperationalError: (sqlite3.OperationalError) no such table: nope\n[SQL: select * from nope]" + OperationalErrorLink),
            database.RunOnFile("--insert", database.Write("t.csv", Dummy), "--query", "select * from nope"));

        CollectionAssert.AreEqual(new[] { "t" }, database.Tables());
        Assert.IsEmpty(database.Rows("select * from t"));
    }

    /// <summary>The first INSERT opens the transaction, so the second input's CREATE is undone with it, and the first's is not.</summary>
    [TestMethod]
    public void Run_SecondInputFails_KeepsOnlyTheFirstTableEmpty()
    {
        using CsvsqlDatabase database = new();

        (int exitCode, _, string error) = database.RunOnFile("--insert", database.Write("t.csv", Dummy), database.Write("u.csv", "a,b\n4,5,6\n"));

        StringAssert.EndsWith(error, "\nValueError: Row 0 has 3 values, but Table only has 2 columns.\n");
        Assert.AreEqual(1, exitCode);
        CollectionAssert.AreEqual(new[] { "t" }, database.Tables());
        Assert.IsEmpty(database.Rows("select * from t"));

        Assert.AreEqual(1, database.RunOnFile("--insert", "--tables", "v,w", "--after-insert", "select * from w", database.PathOf("t.csv"), database.PathOf("t.csv")).ExitCode);
        CollectionAssert.AreEqual(new[] { "t", "v" }, database.Tables());
    }

    [TestMethod]
    public void Run_ExistingTable_IsAnErrorThatChangesNothing()
    {
        using CsvsqlDatabase database = new();
        database.Load("--insert", database.Write("t.csv", Dummy));
        byte[] before = database.Bytes;

        (int exitCode, _, string error) = database.RunOnFile("--insert", database.PathOf("t.csv"));

        StringAssert.StartsWith(error, "OperationalError: (sqlite3.OperationalError) table t already exists\n[SQL: \nCREATE TABLE t (\n");
        Assert.AreEqual(1, exitCode);
        CollectionAssert.AreEqual(before, database.Bytes);
    }

    [TestMethod]
    public void Run_CreateIfNotExists_AddsToTheTable()
    {
        using CsvsqlDatabase database = new();

        database.Load("--insert", "--create-if-not-exists", database.Write("t.csv", Dummy));
        database.Load("--insert", "--create-if-not-exists", database.PathOf("t.csv"));

        CollectionAssert.AreEqual(new[] { "1|2.0|3.0", "1|2.0|3.0" }, database.Rows("select * from t"));
    }

    [TestMethod]
    public void Run_NoCreateWithoutTheTable_CreatesNothing()
    {
        using CsvsqlDatabase database = new();

        (int exitCode, _, string error) = database.RunOnFile("--insert", "--no-create", database.Write("t.csv", Dummy));

        StringAssert.StartsWith(error, "OperationalError: (sqlite3.OperationalError) no such table: t\n[SQL: INSERT INTO t (a, b, c) VALUES (?, ?, ?)]\n");
        Assert.AreEqual(1, exitCode);
        Assert.IsEmpty(database.Bytes);
    }

    [TestMethod]
    public void Run_Overwrite_ReplacesItsTableAndNoOther()
    {
        using CsvsqlDatabase database = new();
        database.Load("--insert", database.Write("t.csv", Dummy), database.Write("u.csv", Dummy));

        database.Load("--insert", "--overwrite", "--tables", "t", database.Write("new.csv", "z,y\n8,9\n"));

        CollectionAssert.AreEqual(new[] { "8.0|9.0" }, database.Rows("select z, y from t"));
        CollectionAssert.AreEqual(new[] { "1|2.0|3.0" }, database.Rows("select * from u"));
    }

    /// <summary>
    /// csvkit loses the old rows here: DROP and CREATE run before any INSERT, so each is committed at once (ADR-0171). Once
    /// rows of an earlier input are inserted, the DROP is part of the transaction and is undone.
    /// </summary>
    [TestMethod]
    public void Run_OverwriteThenAFailure_LosesTheFirstTablesRowsAsCsvkitDoes()
    {
        using CsvsqlDatabase database = new();
        string csv = database.Write("t.csv", Dummy);
        database.Load("--insert", "--tables", "t,u", csv, csv);

        Assert.AreEqual(1, database.RunOnFile("--insert", "--overwrite", "--tables", "t,u", "--query", "select * from nope", csv, csv).ExitCode);

        Assert.IsEmpty(database.Rows("select * from t"));
        CollectionAssert.AreEqual(new[] { "1|2.0|3.0" }, database.Rows("select * from u"));
    }

    [TestMethod]
    public void Run_FileWithAView_IsReadAndNeverRewritten()
    {
        using CsvsqlDatabase database = new();
        byte[] original = new SqliteFileBuilder()
            .Table("t", "CREATE TABLE t(i INTEGER)", [4L], [5L])
            .Schema("view", "v", "v", 0L, "CREATE VIEW v AS SELECT i FROM t")
            .Build();
        File.WriteAllBytes(database.DatabasePath, original);
        string noRows = database.Write("none.csv", "a,b\n");

        Assert.AreEqual((0, "i\n4\n5\n", string.Empty), database.RunOnFile("--query", "select * from t", noRows));

        CollectionAssert.AreEqual(original, database.Bytes);
    }

    /// <summary>Measured from csvsql 2.2.0: whichever statement a view of the table's name stops, the file keeps its bytes.</summary>
    [TestMethod]
    [DataRow("--create-if-not-exists", "t", "cannot modify v because it is a view\n[SQL: INSERT INTO v (a, b) VALUES (?, ?)]")]
    [DataRow("--overwrite", "t", "use DROP VIEW to delete view v\n[SQL: \nDROP TABLE v]")]
    [DataRow("--create-if-not-exists", "gone", "no such table: main.gone\n[SQL: PRAGMA main.table_info(\"v\")]")]
    [DataRow("--overwrite", "gone", "no such table: main.gone\n[SQL: PRAGMA main.table_info(\"v\")]")]
    [DataRow("--overwrite", "v", "view v is circularly defined\n[SQL: PRAGMA main.table_info(\"v\")]")]
    public void Run_TableNameOfAView_FailsAndLeavesTheFile(string option, string readByTheView, string expected)
    {
        using CsvsqlDatabase database = new();
        byte[] original = new SqliteFileBuilder()
            .Table("t", "CREATE TABLE t(a INTEGER)", [4L])
            .Schema("view", "v", "v", 0L, $"CREATE VIEW v AS SELECT a FROM {readByTheView}")
            .Build();
        File.WriteAllBytes(database.DatabasePath, original);

        (int exitCode, string output, string error) = database.RunOnFile("--insert", option, database.Write("v.csv", "a,b\n1,2\n"));

        StringAssert.StartsWith(error, "OperationalError: (sqlite3.OperationalError) " + expected);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(1, exitCode);
        CollectionAssert.AreEqual(original, database.Bytes);
    }

    /// <summary>Lines 115-117 and 146-159: SQLite's file is made before any CSV file is opened.</summary>
    [TestMethod]
    public void Run_MissingCsvFile_HasCreatedTheDatabaseAlready()
    {
        using CsvsqlDatabase database = new();

        Assert.AreEqual((1, string.Empty, "FileNotFoundError: [Errno 2] No such file or directory: 'missing.csv'\n"), database.RunOnFile("missing.csv"));

        Assert.IsEmpty(database.Bytes);
    }

    [TestMethod]
    public void Run_FileThatIsNoDatabase_IsReportedAndLeft()
    {
        using CsvsqlDatabase database = new();
        string text = new('x', 2000);
        database.Write("x.db", text);

        Assert.AreEqual((1, string.Empty, "DatabaseError: (sqlite3.DatabaseError) file is not a database\n(Background on this error at: https://sqlalche.me/e/21/4xp6)\n"), database.RunOnFile("--insert", database.Write("t.csv", Dummy)));

        Assert.AreEqual(text, File.ReadAllText(database.DatabasePath));
    }

    /// <summary>Lines 150-157. The password is in no output, with <c>-v</c> either.</summary>
    [TestMethod]
    public void Run_AnotherDatabase_IsCsvkitsImportErrorWithoutThePassword()
    {
        (int exitCode, string output, string error) = CsvsqlDatabase.Run("-v", "--db", "postgresql://bob:s3cret@host/db", "--insert", "missing.csv");

        StringAssert.StartsWith(error, "ImportError: You don't appear to have the necessary database backend installed for connection string you're trying to use.");
        Assert.IsFalse(error.Contains("s3cret", StringComparison.Ordinal));
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void Run_EngineOption_IsChecked()
    {
        StringAssert.StartsWith(CsvsqlDatabase.Run("--db", "sqlite://", "--engine-option", "nope", "1", "missing.csv").Error, "TypeError: Invalid argument(s) 'nope' sent to create_engine()");
    }

    [TestMethod]
    public void Run_TableOptions_ShapeTheTable()
    {
        using CsvsqlDatabase database = new();

        database.Load("--insert", "--no-constraints", "--db-schema", "main", "--min-col-len", "5", "--col-len-multiplier", "2", database.Write("t.csv", "a,b\nx,z\n"));

        CollectionAssert.AreEqual(new[] { "x|z" }, database.Rows("select * from main.t"));
        CollectionAssert.AreEqual(new[] { "CREATE TABLE t (\n\ta VARCHAR, \n\tb VARCHAR\n)" }, database.CreateTexts());
    }

    [TestMethod]
    public void Run_NullRun_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => CsvsqlConnectionRunners.Default.Run(null!));
    }
}
