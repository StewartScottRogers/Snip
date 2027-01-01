using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Sqlite.Connections;
using Snip.Csvkit.Sqlite.UnitTests.Reading;
using Snip.Csvkit.Sqlite.UnitTests.Writing;

namespace Snip.Csvkit.Sqlite.UnitTests.Connections;

/// <summary>Running statements on a connection, and closing it whether or not they failed.</summary>
[TestClass]
public sealed class DatabaseConnectionUseTests
{
    private const string CannotSave = "cannot save database /db/x.db: Access is refused";

    [TestMethod]
    public void Execute_Statement_ReturnsItsRows()
    {
        Assert.AreEqual(3L, Open(new MemorySqliteFileStore()).Execute("SELECT 3").Rows[0][0].Integer);
    }

    /// <summary>SQLAlchemy 2.1.10 <c>exc.py</c> <c>StatementError._sql_message</c>.</summary>
    [TestMethod]
    public void Execute_Error_IsSqlalchemysWithTheStatement()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => Open(new MemorySqliteFileStore()).Execute("SELECT x"));

        Assert.AreEqual("sqlalchemy.exc.OperationalError", error.TypeName);
        Assert.AreEqual("(sqlite3.OperationalError) no such column: x\n[SQL: SELECT x]\n(Background on this error at: https://sqlalche.me/e/21/e3q8)", error.Message);
    }

    [TestMethod]
    public void UseThenClose_Success_SavesWhatIsCommitted()
    {
        MemorySqliteFileStore files = new();
        DatabaseConnection connection = Open(files);
        using StringWriter standardError = new();

        connection.UseThenClose(() => connection.Execute("CREATE TABLE t(a)"), standardError);

        Assert.IsEmpty(Open(files).Execute("SELECT * FROM t").Rows);
        Assert.AreEqual(string.Empty, standardError.ToString());
    }

    [TestMethod]
    public void UseThenClose_UseFails_ClosesAndRethrows()
    {
        MemorySqliteFileStore files = new();
        DatabaseConnection connection = Open(files);
        using StringWriter standardError = new();

        Assert.ThrowsExactly<InvalidOperationException>(() => connection.UseThenClose(() => CreateThenFail(connection), standardError));

        Assert.IsEmpty(Open(files).Execute("SELECT * FROM t").Rows);
        Assert.AreEqual(string.Empty, standardError.ToString());
    }

    [TestMethod]
    public void UseThenClose_UseIsCancelled_SavesNothing()
    {
        MemorySqliteFileStore files = new();
        DatabaseConnection connection = Open(files);
        using StringWriter standardError = new();

        Assert.ThrowsExactly<OperationCanceledException>(() => connection.UseThenClose(
            () =>
            {
                connection.Execute("CREATE TABLE t(a)");
                throw new OperationCanceledException();
            },
            standardError));

        Assert.ThrowsExactly<PythonException>(() => Open(files).Execute("SELECT * FROM t"));
    }

    [TestMethod]
    public void UseThenClose_CannotSave_Throws()
    {
        MemorySqliteFileStore files = new();
        DatabaseConnection connection = Open(files);
        files.Before["Move"] = () => throw new IOException("Access is refused");
        using StringWriter standardError = new();

        PythonException error = Assert.ThrowsExactly<PythonException>(() => connection.UseThenClose(() => connection.Execute("CREATE TABLE t(a)"), standardError));

        Assert.AreEqual("sqlalchemy.exc.OperationalError", error.TypeName);
        Assert.AreEqual(CannotSave, error.Message);
        Assert.AreEqual(string.Empty, standardError.ToString());
    }

    [TestMethod]
    public void UseThenClose_UseAndSaveFail_ReportsBoth()
    {
        MemorySqliteFileStore files = new();
        DatabaseConnection connection = Open(files);
        files.Before["Move"] = () => throw new IOException("Access is refused");
        using StringWriter standardError = new();

        Assert.ThrowsExactly<InvalidOperationException>(() => connection.UseThenClose(() => CreateThenFail(connection), standardError));

        Assert.AreEqual($"OperationalError: {CannotSave}\n", standardError.ToString());
    }

    /// <summary>SQLAlchemy 2.1.10 <c>engine/default.py</c> lines 894-930 and 1226-1242: only <c>isolation_level</c> is looked at, and None is no level.</summary>
    [TestMethod]
    [DataRow("None", "AttributeError", "'NoneType' object has no attribute 'replace'")]
    [DataRow("True", "AttributeError", "'bool' object has no attribute 'replace'")]
    [DataRow("1", "AttributeError", "'int' object has no attribute 'replace'")]
    [DataRow("1.5", "AttributeError", "'float' object has no attribute 'replace'")]
    [DataRow("autocommit", "NotImplementedError", "Snip does not support the isolation_level AUTOCOMMIT")]
    public void RequireExecutionOptions_BadIsolationLevel_IsRefused(string level, string typeName, string message)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => DatabaseConnection.RequireExecutionOptions([KeyValuePair.Create("isolation_level", level)]));

        Assert.AreEqual(typeName, error.TypeName);
        Assert.AreEqual(message, error.Message);
    }

    [TestMethod]
    public void RequireExecutionOptions_OthersAndTheLastLevel_AreAccepted()
    {
        DatabaseConnection.RequireExecutionOptions([KeyValuePair.Create("anything", "1")]);
        DatabaseConnection.RequireExecutionOptions([KeyValuePair.Create("isolation_level", "nope"), KeyValuePair.Create("isolation_level", "read_uncommitted")]);
    }

    /// <summary>CPython 3.14.0 <c>Objects/bytesobject.c</c>, <c>PyBytes_Repr</c>.</summary>
    [TestMethod]
    [DataRow("", "b''")]
    [DataRow("090A0D5C", @"b'\t\n\r\\'")]
    [DataRow("001F207E7FFF", @"b'\x00\x1f ~\x7f\xff'")]
    [DataRow("27", "b\"'\"")]
    [DataRow("22", "b'\"'")]
    [DataRow("2722", "b'\\'\"'")]
    public void PythonBytesRepr_Bytes_AreQuotedAsPythonQuotesThem(string hexadecimal, string expected)
    {
        Assert.AreEqual(expected, PythonBytes.Repr(Convert.FromHexString(hexadecimal)));
    }

    [TestMethod]
    [DataRow(true, true, "line_number,a,b,c,d,e\n1,,1,1.0,x,b'A'\n")]
    [DataRow(false, false, ",1,1.0,x,b'A'\n")]
    public void SqlResultCsvWrite_EveryStorageClass_IsPythonsValue(bool lineNumbers, bool header, string expected)
    {
        using StringWriter output = new();

        SqlResultCsv.Write(Open(new MemorySqliteFileStore()).Execute("SELECT NULL AS a, 1 AS b, 1.0 AS c, 'x' AS d, x'41' AS e"), output, lineNumbers, header);

        Assert.AreEqual(expected, output.ToString());
    }

    [TestMethod]
    public void SqlResultCsvWrite_StatementWithoutRows_WritesNothing()
    {
        using StringWriter output = new();

        SqlResultCsv.Write(Open(new MemorySqliteFileStore()).Execute("CREATE TABLE t(a)"), output, true, true);

        Assert.AreEqual(string.Empty, output.ToString());
    }

    [TestMethod]
    public void OfUnreadableDatabase_WithAndWithoutAStatement_NamesIt()
    {
        Sql.SqlException error = Assert.ThrowsExactly<Sql.SqlException>(() => DatabaseFiles.Read(new byte[2000]));

        Assert.AreEqual("(sqlite3.DatabaseError) file is not a database\n[SQL: SELECT 1]\n(Background on this error at: https://sqlalche.me/e/21/4xp6)", DatabaseErrors.OfUnreadableDatabase(error, "SELECT 1").Message);
        Assert.AreEqual("(sqlite3.DatabaseError) file is not a database\n(Background on this error at: https://sqlalche.me/e/21/4xp6)", DatabaseErrors.OfUnreadableDatabase(error, string.Empty).Message);
    }

    private static void CreateThenFail(DatabaseConnection connection)
    {
        connection.Execute("CREATE TABLE t(a)");
        throw new InvalidOperationException();
    }

    private static DatabaseConnection Open(MemorySqliteFileStore files) => DatabaseConnection.Open("sqlite:///x.db", [], TimeProvider.System, files);
}
