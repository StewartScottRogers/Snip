using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Execution.Statements;
using Snip.Csvkit.Sql.Session;
using Snip.Csvkit.Sql.Storage;
using static Snip.Csvkit.Sql.UnitTests.Session.SessionQueries;

namespace Snip.Csvkit.Sql.UnitTests.Session;

/// <summary>
/// Rows a database file already holds. "Observed" is the sqlite3 3.50.4 shell reading a file whose schema text was changed
/// through <c>PRAGMA writable_schema</c> after its rows were written.
/// </summary>
[TestClass]
public sealed class SqlStoredRowLoadTests
{
    private static readonly SqlQualifiedName T = new("main", "t");

    // Observed: every row is read back.
    [TestMethod]
    public void LoadStoredRows_RowsBreakingEveryConstraint_AreStoredAndLaterStatementsAreChecked()
    {
        SqlSession session = NewSession("CREATE TABLE t(a UNIQUE CHECK(a > 5), b NOT NULL)");

        int loaded = session.LoadStoredRows(T, [Row(1, Int(1), SqlValue.Null), Row(2, Int(1), Int(2))]);

        Assert.AreEqual(2, loaded);
        Assert.AreEqual("1,NULL;1,2", RowsOf(session, "SELECT * FROM t"));
        Assert.AreEqual("CHECK constraint failed: a > 5", ErrorOf(session, "INSERT INTO t VALUES (2, 2)"));
        Assert.AreEqual("NOT NULL constraint failed: t.b", ErrorOf(session, "INSERT INTO t VALUES (9, NULL)"));
        session.Execute("INSERT INTO t VALUES (9, 9)");
        Assert.AreEqual("UNIQUE constraint failed: t.a", ErrorOf(session, "INSERT INTO t VALUES (9, 9)"));
        Assert.AreEqual("CHECK constraint failed: a > 5", ErrorOf(session, "UPDATE t SET a = 2 WHERE a = 9"));
    }

    /// <summary>CREATE TABLE AS makes a table with no constraints, and copying the rows into one that has them checks each.</summary>
    [TestMethod]
    public void LoadStoredRows_RowsCopiedBySql_AreCheckedAgain()
    {
        SqlSession session = NewSession("CREATE TABLE t(a CHECK(a > 5))", "CREATE TABLE u(a CHECK(a > 5))");
        session.LoadStoredRows(T, [Row(1, Int(1))]);

        session.Execute("CREATE TABLE copy AS SELECT * FROM t");

        Assert.AreEqual("1", RowsOf(session, "SELECT * FROM copy"));
        Assert.AreEqual("CHECK constraint failed: a > 5", ErrorOf(session, "INSERT INTO u SELECT * FROM t"));
    }

    /// <summary>The rowid is kept, and is the INTEGER PRIMARY KEY's value whatever the record holds (fileformat2.html 2.3).</summary>
    [TestMethod]
    public void LoadStoredRows_RowIds_AreKept()
    {
        SqlSession session = NewSession("CREATE TABLE t(id INTEGER PRIMARY KEY, a)");

        session.LoadStoredRows(T, [Row(9, SqlValue.Null, Int(1)), Row(4, Int(70), Int(2))]);

        Assert.AreEqual("4,2;9,1", RowsOf(session, "SELECT * FROM t"));
    }

    [TestMethod]
    public void LoadStoredRows_ShortAndLongRows_TakeDefaultsAndDropTheRest()
    {
        SqlSession session = NewSession("CREATE TABLE t(a TEXT, b DEFAULT 'd', c)");

        session.LoadStoredRows(T, [Row(1), Row(2, Int(1), Int(2), Int(3), Int(4))]);

        Assert.AreEqual("null,NULL,d,NULL;text,1,2,3", RowsOf(session, "SELECT typeof(a), a, b, c FROM t"));
    }

    /// <summary>Observed for every row: only a constant is read from the schema, and nothing else is evaluated.</summary>
    [TestMethod]
    [DataRow("5", "integer,5")]
    [DataRow("-5", "integer,-5")]
    [DataRow("(+3)", "integer,3")]
    [DataRow("(- - 4)", "integer,4")]
    [DataRow("TRUE", "integer,1")]
    [DataRow("(TRUE)", "integer,1")]
    [DataRow("(-TRUE)", "integer,-1")]
    [DataRow("(NULL)", "null,NULL")]
    [DataRow("(- CAST('5' AS INTEGER))", "integer,-5")]
    [DataRow("(~5)", "null,NULL")]
    [DataRow("(NOT 1)", "null,NULL")]
    [DataRow("(1+2)", "null,NULL")]
    [DataRow("(- (1+2))", "null,NULL")]
    [DataRow("(CAST(abs(1) AS INTEGER))", "null,NULL")]
    [DataRow("(5 COLLATE NOCASE)", "null,NULL")]
    [DataRow("(random())", "null,NULL")]
    [DataRow("CURRENT_TIME", "null,NULL")]
    [DataRow("CURRENT_DATE", "null,NULL")]
    [DataRow("CURRENT_TIMESTAMP", "null,NULL")]
    public void LoadStoredRows_MissingValue_IsAConstantDefaultOrNull(string value, string expected)
    {
        SqlSession session = NewSession($"CREATE TABLE t(a, z DEFAULT {value})");

        session.LoadStoredRows(T, [Row(1, Int(1)), Row(2, Int(1))]);

        Assert.AreEqual($"{expected};{expected}", RowsOf(session, "SELECT typeof(z), z FROM t"));
    }

    /// <summary>autoinc.html: the next rowid is one more than the largest the table ever held.</summary>
    [TestMethod]
    public void LoadStoredRows_AutoincrementTable_NotesTheLargestRowId()
    {
        SqlSession session = NewSession("CREATE TABLE t(id INTEGER PRIMARY KEY AUTOINCREMENT)");

        session.LoadStoredRows(T, []);
        Assert.AreEqual(string.Empty, RowsOf(session, "SELECT * FROM sqlite_sequence"));
        session.LoadStoredRows(T, [Row(3), Row(8)]);

        Assert.AreEqual("t,8", RowsOf(session, "SELECT * FROM sqlite_sequence"));
    }

    [TestMethod]
    public void LoadStoredRows_UniqueIndexExpressionThatFails_StoresNoRowAndCanBeRolledBack()
    {
        SqlSession session = NewSession("CREATE TABLE t(a)", "CREATE UNIQUE INDEX i ON t(abs(a))");

        SqlException error = Assert.ThrowsExactly<SqlException>(() => session.LoadStoredRows(T, [Row(1, Int(1)), Row(2, Int(long.MinValue))]));

        Assert.AreEqual("integer overflow", error.Message);
        Assert.AreEqual("1", RowsOf(session, "SELECT a FROM t"));
        session.Rollback();
        Assert.AreEqual("0", RowsOf(session, "SELECT count(*) FROM t"));
    }

    /// <summary>
    /// A STRICT table's rows are held to its types as the file has them, before any affinity: <c>'5'</c> in an INT column is
    /// no 5. The message is that of <c>PRAGMA integrity_check</c> (observed), and the row is not stored.
    /// </summary>
    [TestMethod]
    public void LoadStoredRows_StrictTablesValueOfAnotherType_IsRefused()
    {
        SqlSession session = NewSession("CREATE TABLE t(a INT, r REAL, f ANY) STRICT");

        session.LoadStoredRows(T, [Row(1, Int(5), Int(5), SqlValue.FromText("5"))]);
        SqlException error = Assert.ThrowsExactly<SqlException>(() => session.LoadStoredRows(T, [Row(2, SqlValue.FromText("5"))]));

        Assert.AreEqual("non-INT value in t.a", error.Message);
        Assert.AreEqual("integer,5,real,5.0,text,5", RowsOf(session, "SELECT typeof(a), a, typeof(r), r, typeof(f), f FROM t"));
    }

    [TestMethod]
    public void LoadStoredRows_MissingTable_OpensNoTransaction()
    {
        SqlSession session = NewSession();

        SqlException error = Assert.ThrowsExactly<SqlException>(() => session.LoadStoredRows(T, []));

        Assert.AreEqual("no such table: main.t", error.Message);
        Assert.IsFalse(session.IsInTransaction);
    }

    private static SqlTableRow Row(long rowId, params SqlValue[] values) => new(rowId, values);

    private static SqlValue Int(long value) => SqlValue.FromInteger(value);
}
