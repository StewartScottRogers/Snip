using static Snip.Csvkit.Sql.UnitTests.Execution.Statements.StatementScripts;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>
/// Constraints and their conflict resolution: sqlite.org <c>lang_createtable.html</c> 3.4 to 3.7 (NOT NULL, PRIMARY KEY,
/// UNIQUE, CHECK) and <c>lang_conflict.html</c> (ROLLBACK, ABORT, FAIL, IGNORE, REPLACE), SQLite 3.50.4 documentation.
/// Messages, the order constraints are checked in, and the rows left were observed from the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlRowWriterTests
{
    [TestMethod]
    [DataRow("CREATE TABLE t(a NOT NULL, b); INSERT INTO t(b) VALUES(1)", "NOT NULL constraint failed: t.a")]
    [DataRow("CREATE TABLE t(a NOT NULL, b NOT NULL DEFAULT 5); INSERT INTO t VALUES(1, NULL)", "NOT NULL constraint failed: t.b", DisplayName = "An explicit NULL is not the DEFAULT")]
    [DataRow("CREATE TABLE t(a NOT NULL); INSERT OR REPLACE INTO t VALUES(NULL)", "NOT NULL constraint failed: t.a", DisplayName = "REPLACE without a DEFAULT is ABORT")]
    [DataRow("CREATE TABLE t(a); INSERT INTO t(rowid,a) VALUES(1,'x'); INSERT INTO t(rowid,a) VALUES(1,'y')", "UNIQUE constraint failed: t.rowid")]
    [DataRow("CREATE TABLE u(id INTEGER PRIMARY KEY, a); INSERT INTO u VALUES(1,'x'); INSERT INTO u VALUES(1,'y')", "UNIQUE constraint failed: u.id")]
    [DataRow("CREATE TABLE w4(id INT PRIMARY KEY, a); INSERT INTO w4 VALUES('x', 1); INSERT INTO w4 VALUES('x', 2)", "UNIQUE constraint failed: w4.id")]
    [DataRow("CREATE TABLE t(a UNIQUE, b TEXT COLLATE NOCASE UNIQUE, c, UNIQUE(a, c)); INSERT INTO t VALUES(1,'x',1); INSERT INTO t VALUES(1.0,'y',2)", "UNIQUE constraint failed: t.a", DisplayName = "1.0 is 1")]
    [DataRow("CREATE TABLE t(a UNIQUE, b TEXT COLLATE NOCASE UNIQUE); INSERT INTO t VALUES(1,'x'); INSERT INTO t VALUES(2,'X')", "UNIQUE constraint failed: t.b", DisplayName = "The column's collation")]
    [DataRow("CREATE TABLE u(a INTEGER UNIQUE); INSERT INTO u VALUES('1'); INSERT INTO u VALUES(1)", "UNIQUE constraint failed: u.a", DisplayName = "After affinity")]
    [DataRow("CREATE TABLE t(a, b, UNIQUE(a, b)); INSERT INTO t VALUES(1, 2); INSERT INTO t VALUES(1, 2)", "UNIQUE constraint failed: t.a, t.b")]
    [DataRow("CREATE TABLE ck(a CHECK(a > 0), b NOT NULL); INSERT INTO ck VALUES(0, NULL)", "NOT NULL constraint failed: ck.b", DisplayName = "NOT NULL before CHECK")]
    [DataRow("CREATE TABLE ord(a UNIQUE, b NOT NULL, id INTEGER PRIMARY KEY); INSERT INTO ord VALUES(1, 1, 1); INSERT INTO ord VALUES(1, 1, 1)", "UNIQUE constraint failed: ord.id", DisplayName = "The rowid before UNIQUE")]
    [DataRow("CREATE TABLE ux(a UNIQUE, b UNIQUE, c UNIQUE); INSERT INTO ux VALUES(1,1,1),(2,2,2),(3,3,3); INSERT INTO ux VALUES(1,2,3)", "UNIQUE constraint failed: ux.c", DisplayName = "The latest UNIQUE first")]
    [DataRow("CREATE TABLE ux(a UNIQUE, b UNIQUE, c UNIQUE); INSERT INTO ux VALUES(1,1,1),(2,2,2); CREATE UNIQUE INDEX ia ON ux(c); CREATE UNIQUE INDEX ib ON ux(a); INSERT INTO ux VALUES(1,9,2)", "UNIQUE constraint failed: ux.a")]
    [DataRow("CREATE TABLE pk(x UNIQUE, y, PRIMARY KEY(y)); INSERT INTO pk VALUES(1,1); INSERT INTO pk VALUES(1,1)", "UNIQUE constraint failed: pk.y")]
    [DataRow("CREATE TABLE r(a UNIQUE ON CONFLICT REPLACE, b UNIQUE); INSERT INTO r VALUES(1,1),(2,2); INSERT INTO r VALUES(1,2)", "UNIQUE constraint failed: r.b", DisplayName = "ON CONFLICT REPLACE last")]
    [DataRow("CREATE TABLE v(a UNIQUE ON CONFLICT IGNORE, b); INSERT INTO v VALUES(1,1); INSERT OR ABORT INTO v VALUES(1,3)", "UNIQUE constraint failed: v.a", DisplayName = "The statement's OR wins")]
    [DataRow("CREATE TABLE t(a CHECK (a > 0)); INSERT INTO t VALUES(0)", "CHECK constraint failed: a > 0")]
    [DataRow("CREATE TABLE t(b CONSTRAINT bpos CHECK(b>0)); INSERT INTO t VALUES(0)", "CHECK constraint failed: bpos")]
    [DataRow("CREATE TABLE t(c, CHECK ( c  <  10 )); INSERT INTO t VALUES(10)", "CHECK constraint failed: c  <  10")]
    [DataRow("CREATE TABLE t(c, CONSTRAINT named CHECK(c <> 5)); INSERT INTO t VALUES(5)", "CHECK constraint failed: named")]
    [DataRow("CREATE TABLE t(a CHECK(a > 0)); INSERT OR REPLACE INTO t VALUES(0)", "CHECK constraint failed: a > 0", DisplayName = "REPLACE is ABORT for CHECK")]
    [DataRow("CREATE TABLE u(a, CHECK(a>0) ON CONFLICT IGNORE); INSERT INTO u VALUES(0)", "CHECK constraint failed: a>0", DisplayName = "A CHECK's own ON CONFLICT does nothing")]
    [DataRow("CREATE TABLE w(a CHECK(a)); INSERT INTO w VALUES('abc')", "CHECK constraint failed: a")]
    [DataRow("CREATE TABLE \"Ab\"(x CHECK(x>0)); INSERT INTO ab VALUES(0)", "CHECK constraint failed: x>0")]
    [DataRow("CREATE TABLE v(a CHECK(a='x'), b TEXT CHECK(b > 5)); INSERT INTO v VALUES('x', '6'); INSERT INTO v VALUES('y', 7)", "CHECK constraint failed: a='x'")]
    [DataRow("CREATE TABLE nn(a, b NOT NULL ON CONFLICT REPLACE); INSERT INTO nn VALUES(1, NULL)", "NOT NULL constraint failed: nn.b")]
    public void Write_ConstraintFails_IsSqliteError(string sql, string expected)
    {
        string error = ErrorOf(sql);

        Assert.AreEqual(expected, error);
    }

    [TestMethod]
    [DataRow("CREATE TABLE t(a NOT NULL, b NOT NULL DEFAULT 5, c INTEGER PRIMARY KEY NOT NULL); INSERT OR REPLACE INTO t VALUES(1, NULL, NULL); INSERT OR IGNORE INTO t VALUES(NULL, 1, NULL)", "t", "1,1,5,1", DisplayName = "REPLACE gives NOT NULL its DEFAULT; IGNORE skips")]
    [DataRow("CREATE TABLE u(a TEXT PRIMARY KEY, b); INSERT INTO u VALUES(NULL,1),(NULL,2)", "u", "1,NULL,1\n2,NULL,2", DisplayName = "3.5: NULLs are distinct in a non-INTEGER PRIMARY KEY")]
    [DataRow("CREATE TABLE u2(a NOT NULL ON CONFLICT IGNORE, b); INSERT INTO u2 VALUES(NULL, 1),(2,2)", "u2", "1,2,2")]
    [DataRow("CREATE TABLE nn(a NOT NULL ON CONFLICT REPLACE DEFAULT 'd', b); INSERT INTO nn VALUES(NULL, 1)", "nn", "1,'d',1")]
    [DataRow("CREATE TABLE ip(id INTEGER PRIMARY KEY ON CONFLICT IGNORE, b); INSERT INTO ip VALUES(1,'a'); INSERT INTO ip VALUES(1,'b')", "ip", "1,1,'a'")]
    [DataRow("CREATE TABLE t(a UNIQUE, b TEXT COLLATE NOCASE UNIQUE, c, UNIQUE(a, c)); INSERT INTO t VALUES(1,'x',1); INSERT INTO t VALUES('1','z',3); INSERT INTO t VALUES(NULL,NULL,5),(NULL,NULL,5); INSERT OR IGNORE INTO t VALUES(1,'q',9),(3,'w',9); INSERT OR REPLACE INTO t VALUES(4,'X',9)", "t", "2,'1','z',3\n3,NULL,NULL,5\n4,NULL,NULL,5\n5,3,'w',9\n6,4,'X',9", DisplayName = "Observed: NULLs never conflict; REPLACE deletes the row in the way")]
    [DataRow("CREATE TABLE t(a CHECK (a > 0)); INSERT INTO t VALUES(NULL); INSERT OR IGNORE INTO t VALUES(0)", "t", "1,NULL", DisplayName = "3.7: a NULL CHECK passes")]
    [DataRow("CREATE TABLE t(id INTEGER PRIMARY KEY, a UNIQUE, b CHECK(b <> 0), c NOT NULL DEFAULT 'dc'); INSERT INTO t VALUES(1,'x',1,'c1'),(2,'y',2,'c2'),(3,'z',3,'c3'); INSERT OR REPLACE INTO t VALUES(2,'z',9,NULL); REPLACE INTO t(a,b) VALUES('x', 4)", "t", "2,2,'z',9,'dc'\n3,3,'x',4,'dc'", DisplayName = "lang_conflict: REPLACE replaces the rowid's row and each UNIQUE's")]
    public void Write_ConflictResolution_LeavesTheRows(string sql, string table, string expected)
    {
        string rows = RunAndDump(sql, table);

        Assert.AreEqual(expected, rows);
    }

    /// <summary>lang_conflict, observed: ABORT undoes the statement, FAIL keeps its rows before the failure, ROLLBACK undoes the transaction.</summary>
    [TestMethod]
    public void Write_Resolution_UndoesAsMuchAsItSays()
    {
        string transcript = Run(
            "CREATE TABLE t(a UNIQUE); INSERT INTO t VALUES(5);"
            + "INSERT INTO t VALUES(1),(5),(2); SELECT 'abort', * FROM t;"
            + "INSERT OR FAIL INTO t VALUES(1),(5),(2); SELECT 'fail', * FROM t;"
            + "BEGIN; INSERT INTO t VALUES(7); INSERT OR ROLLBACK INTO t VALUES(8),(5); SELECT 'rb', * FROM t; COMMIT;"
            + "INSERT OR ROLLBACK INTO t VALUES(9),(5); SELECT 'rb2', * FROM t;"
            + "BEGIN; INSERT INTO t VALUES(10); INSERT INTO t VALUES(5); SELECT 'abort-in-tx', * FROM t; ROLLBACK;"
            + "CREATE TABLE u(a UNIQUE ON CONFLICT ROLLBACK); BEGIN; INSERT INTO u VALUES(1); INSERT INTO u VALUES(1); SELECT 'u', * FROM u; COMMIT");

        Assert.AreEqual(
            "error: UNIQUE constraint failed: t.a\n'abort',5\n"
            + "error: UNIQUE constraint failed: t.a\n'fail',5\n'fail',1\n"
            + "error: UNIQUE constraint failed: t.a\n'rb',5\n'rb',1\nerror: cannot commit - no transaction is active\n"
            + "error: UNIQUE constraint failed: t.a\n'rb2',5\n'rb2',1\n"
            + "error: UNIQUE constraint failed: t.a\n'abort-in-tx',5\n'abort-in-tx',1\n'abort-in-tx',10\n"
            + "error: UNIQUE constraint failed: u.a\nerror: cannot commit - no transaction is active",
            transcript);
    }
}
