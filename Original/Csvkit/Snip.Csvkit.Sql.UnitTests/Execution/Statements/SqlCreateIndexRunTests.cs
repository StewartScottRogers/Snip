using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Execution.Statements;
using static Snip.Csvkit.Sql.UnitTests.Execution.Statements.StatementScripts;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>
/// <c>CREATE [UNIQUE] INDEX</c>: sqlite.org <c>lang_createindex.html</c>, <c>expridx.html</c> and <c>partialindex.html</c>,
/// SQLite 3.50.4 documentation. Messages were observed from the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlCreateIndexRunTests
{
    [TestMethod]
    [DataRow("CREATE TABLE t(a); CREATE INDEX t ON t(a)", "there is already a table named t")]
    [DataRow("CREATE TABLE t(a); CREATE INDEX i ON t(a); CREATE INDEX I ON t(a)", "index I already exists")]
    [DataRow("CREATE INDEX i ON t(a)", "no such table: main.t")]
    [DataRow("CREATE INDEX main.i ON t(a)", "no such table: main.t")]
    [DataRow("CREATE INDEX nope.i ON t(a)", "unknown database nope")]
    [DataRow("CREATE TABLE t(a); CREATE INDEX temp.p ON t(a)", "cannot create a TEMP index on non-TEMP table \"t\"")]
    [DataRow("CREATE INDEX temp.p ON t(a)", "no such table: t")]
    [DataRow("CREATE TABLE t(a); CREATE INDEX i ON t(b)", "no such column: b")]
    [DataRow("CREATE TABLE t(a); CREATE INDEX i ON t(a+(SELECT 1))", "subqueries prohibited in index expressions")]
    [DataRow("CREATE TABLE t(a); CREATE INDEX i ON t(random())", "non-deterministic functions prohibited in index expressions")]
    [DataRow("CREATE TABLE t(a); CREATE INDEX n2 ON t(rowid)", "no such column: rowid")]
    [DataRow("CREATE TABLE t(a); CREATE INDEX k ON t(a) WHERE nope", "no such column: nope")]
    [DataRow("CREATE TABLE t(a); CREATE INDEX k ON t(a COLLATE foo)", "no such collation sequence: foo")]
    [DataRow("CREATE TABLE t(a); CREATE INDEX sqlite_i ON t(a)", "object name reserved for internal use: sqlite_i")]
    [DataRow("CREATE TABLE t(a,b); INSERT INTO t VALUES(1,1),(1,2); CREATE UNIQUE INDEX i ON t(a)", "UNIQUE constraint failed: t.a")]
    [DataRow("CREATE TABLE t(a,b); INSERT INTO t VALUES(1,1),(1,2); CREATE UNIQUE INDEX k ON t(a+0)", "UNIQUE constraint failed: index 'k'")]
    [DataRow("CREATE TABLE t(a,b); INSERT INTO t VALUES(1,1),(1,2); CREATE UNIQUE INDEX j ON t(a,b); INSERT INTO t VALUES(1,1)", "UNIQUE constraint failed: t.a, t.b")]
    [DataRow("CREATE TABLE t(a TEXT, b); CREATE UNIQUE INDEX i ON t(a COLLATE NOCASE); INSERT INTO t VALUES('x',1); INSERT INTO t VALUES('X',1)", "UNIQUE constraint failed: t.a")]
    [DataRow("CREATE TABLE t(a TEXT, b); CREATE UNIQUE INDEX j ON t(b) WHERE b > 5; INSERT INTO t VALUES('p',1); INSERT INTO t VALUES('q',1); INSERT INTO t VALUES('q',6); INSERT INTO t VALUES('r',6)", "UNIQUE constraint failed: t.b", DisplayName = "partialindex.html: only rows WHERE is true for")]
    [DataRow("CREATE TABLE t(a TEXT, b); INSERT INTO t VALUES('q', 1); CREATE UNIQUE INDEX m ON t(b+0); INSERT INTO t VALUES('Q', 1.0)", "UNIQUE constraint failed: index 'm'")]
    public void Run_BadIndexOrRow_IsSqliteError(string sql, string expected)
    {
        string error = ErrorOf(sql);

        Assert.AreEqual(expected, error);
    }

    [TestMethod]
    [DataRow("CREATE TABLE t(a); CREATE INDEX i ON t(a); CREATE INDEX IF NOT EXISTS i ON t(b); SELECT 'ok'", "'ok'")]
    [DataRow("CREATE TABLE t(a); CREATE INDEX main.p ON t(a); CREATE INDEX n ON t(a, A); SELECT 'ok'", "'ok'")]
    [DataRow("CREATE TEMP TABLE t(a); CREATE UNIQUE INDEX i ON t(a); INSERT INTO t VALUES(1); INSERT INTO t VALUES(1)", "error: UNIQUE constraint failed: t.a", DisplayName = "An index on a TEMP table is TEMP")]
    [DataRow("CREATE TABLE t(a); CREATE INDEX i ON t(a DESC); INSERT INTO t VALUES(1); INSERT INTO t VALUES(1); SELECT * FROM t", "1\n1", DisplayName = "A plain index holds nothing to")]
    [DataRow("CREATE TABLE t(a, b); CREATE UNIQUE INDEX i ON t(a, b); INSERT INTO t VALUES(1, NULL); INSERT INTO t VALUES(1, NULL); SELECT * FROM t", "1,NULL\n1,NULL", DisplayName = "lang_createindex: NULLs are distinct")]
    [DataRow("CREATE TABLE t(a REAL); CREATE UNIQUE INDEX i ON t(a); INSERT INTO t VALUES(0.0); INSERT INTO t VALUES(-0.0)", "error: UNIQUE constraint failed: t.a")]
    [DataRow("CREATE TABLE t(a COLLATE RTRIM UNIQUE); INSERT INTO t VALUES('x'); INSERT INTO t VALUES('x  ')", "error: UNIQUE constraint failed: t.a")]
    [DataRow("CREATE TABLE t(a UNIQUE); INSERT INTO t VALUES(x'01'); INSERT INTO t VALUES(x'02'); INSERT INTO t VALUES(x'01')", "error: UNIQUE constraint failed: t.a")]
    [DataRow("CREATE TABLE t(a UNIQUE); INSERT INTO t VALUES(CAST(x'610062' AS TEXT)); INSERT INTO t VALUES(CAST(x'610063' AS TEXT)); SELECT a FROM t", "'a\0b'\n'a\0c'")]
    public void Run_Index_HoldsUniqueKeys(string sql, string expected)
    {
        string transcript = Run(sql);

        Assert.AreEqual(expected, transcript);
    }

    [TestMethod]
    public void Run_IndexWithoutText_IsRefused()
    {
        SqlStatementExecutor database = NewDatabase();
        Run(database, "CREATE TABLE t(a)");
        SqlCreateIndexStatement create = (SqlCreateIndexStatement)Parse("CREATE INDEX i ON t(a)")[0] with { Definition = null };

        SqlException error = Assert.ThrowsExactly<SqlException>(() => database.Execute(create));

        Assert.AreEqual("CREATE INDEX without its text is not supported yet", error.Message);
        Assert.HasCount(1, database.Catalogue.MainObjects);
    }
}
