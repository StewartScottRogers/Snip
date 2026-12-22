using Snip.Csvkit.Sql.Session;
using static Snip.Csvkit.Sql.UnitTests.Session.SessionQueries;

namespace Snip.Csvkit.Sql.UnitTests.Session;

/// <summary>
/// The class CPython v3.14.0 raises for each error. For SQLite's errors it is <c>get_exception_class</c>'s answer
/// (<c>Modules/_sqlite/util.c</c>) to the result code the sqlite3 3.50.4 shell prints after the message (observed; the
/// shell prints none for <c>SQLITE_ERROR</c>).
/// </summary>
[TestClass]
public sealed class SqlSessionErrorClassTests
{
    [TestMethod]
    [DataRow("SELECT FROM t", "near \"FROM\": syntax error", DisplayName = "A syntax error")]
    [DataRow("SELECT * FROM missing", "no such table: missing", DisplayName = "A missing table")]
    [DataRow("SELECT abs(-9223372036854775808)", "integer overflow", DisplayName = "A function's error")]
    public void Execute_SqliteError_IsOperationalError(string sql, string message)
    {
        AssertError(sql, message, PythonSqliteErrorClass.OperationalError, "get_exception_class: SQLITE_ERROR (1)");
    }

    [TestMethod]
    [DataRow("INSERT INTO t VALUES (2, NULL, 3)", "NOT NULL constraint failed: t.b")]
    [DataRow("INSERT INTO t VALUES (1, 2, 3)", "UNIQUE constraint failed: t.a")]
    [DataRow("INSERT INTO t VALUES (2, 2, -3)", "CHECK constraint failed: c > 0")]
    [DataRow("INSERT INTO k VALUES (1)", "UNIQUE constraint failed: k.id")]
    [DataRow("CREATE UNIQUE INDEX i ON r(z)", "UNIQUE constraint failed: r.z")]
    public void Execute_ConstraintFailure_IsIntegrityError(string sql, string message)
    {
        AssertError(sql, message, PythonSqliteErrorClass.IntegrityError, "get_exception_class: SQLITE_CONSTRAINT (19)");
    }

    [TestMethod]
    [DataRow("INSERT INTO k VALUES ('x')", DisplayName = "A rowid")]
    [DataRow("SELECT 1 LIMIT 'x'", DisplayName = "A LIMIT")]
    public void Execute_DatatypeMismatch_IsIntegrityError(string sql)
    {
        AssertError(sql, "datatype mismatch", PythonSqliteErrorClass.IntegrityError, "get_exception_class: SQLITE_MISMATCH (20)");
    }

    [TestMethod]
    public void Execute_ValuePastTheLengthLimit_IsDataError()
    {
        AssertError("SELECT zeroblob(3000000000)", "string or blob too big", PythonSqliteErrorClass.DataError, "get_exception_class: SQLITE_TOOBIG (18)");
    }

    [TestMethod]
    public void Execute_SecondStatement_IsProgrammingError()
    {
        AssertError(
            "SELECT 1; SELECT 2",
            "You can only execute one statement at a time.",
            PythonSqliteErrorClass.ProgrammingError,
            "pysqlite_statement_create, Modules/_sqlite/statement.c");
    }

    [TestMethod]
    public void Execute_MissingBinding_IsProgrammingError()
    {
        AssertError(
            "SELECT ?",
            "Incorrect number of bindings supplied. The current statement uses 1, and there are 0 supplied.",
            PythonSqliteErrorClass.ProgrammingError,
            "bind_parameters, Modules/_sqlite/cursor.c");
    }

    private static void AssertError(string sql, string message, PythonSqliteErrorClass pythonClass, string source)
    {
        SqlSession session = NewSession(
            "CREATE TABLE t(a UNIQUE, b NOT NULL, c CHECK(c > 0))",
            "INSERT INTO t VALUES (1, 2, 3)",
            "CREATE TABLE k(id INTEGER PRIMARY KEY)",
            "INSERT INTO k VALUES (1)",
            "CREATE TABLE r(z)",
            "INSERT INTO r VALUES (1), (1)");

        SqlException error = Assert.ThrowsExactly<SqlException>(() => session.Execute(sql));

        Assert.AreEqual((message, pythonClass), (error.Message, error.PythonClass), source);
    }
}
