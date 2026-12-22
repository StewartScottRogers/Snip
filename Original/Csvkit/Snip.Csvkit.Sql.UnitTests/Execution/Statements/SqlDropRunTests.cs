using static Snip.Csvkit.Sql.UnitTests.Execution.Statements.StatementScripts;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>
/// <c>DROP</c>: sqlite.org <c>lang_droptable.html</c>, <c>lang_dropindex.html</c>, <c>lang_dropview.html</c> and
/// <c>lang_droptrigger.html</c>, SQLite 3.50.4 documentation. Messages were observed from the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlDropRunTests
{
    [TestMethod]
    [DataRow("DROP TABLE t", "no such table: t")]
    [DataRow("DROP INDEX i", "no such index: i")]
    [DataRow("DROP VIEW v", "no such view: v")]
    [DataRow("DROP TRIGGER tr", "no such trigger: tr")]
    [DataRow("DROP TABLE main.t", "no such table: main.t")]
    [DataRow("DROP TABLE nope.t", "no such table: nope.t")]
    [DataRow("CREATE TABLE t(a); DROP VIEW t", "use DROP TABLE to delete table t")]
    [DataRow("CREATE TABLE t(a); CREATE INDEX i ON t(a); DROP TABLE i", "no such table: i")]
    [DataRow("CREATE TABLE t(a); CREATE INDEX i ON t(a); DROP TABLE T; DROP INDEX i", "no such index: i", DisplayName = "A table's indexes go with it")]
    [DataRow("DROP TABLE SQLITE_MASTER", "table sqlite_master may not be dropped")]
    [DataRow("CREATE TABLE t(id INTEGER PRIMARY KEY AUTOINCREMENT); DROP TABLE sqlite_sequence", "table sqlite_sequence may not be dropped")]
    [DataRow("DROP TABLE sqlite_nothing", "no such table: sqlite_nothing")]
    [DataRow("DROP INDEX sqlite_nothing", "no such index: sqlite_nothing")]
    [DataRow("CREATE TABLE t(a); DROP TABLE t; SELECT * FROM t", "no such table: t")]
    [DataRow("CREATE TABLE t(a UNIQUE); DROP INDEX sqlite_autoindex_t_1", "index associated with UNIQUE or PRIMARY KEY constraint cannot be dropped")]
    [DataRow("CREATE TABLE t(a UNIQUE); DROP INDEX IF EXISTS main.SQLITE_AUTOINDEX_T_1", "index associated with UNIQUE or PRIMARY KEY constraint cannot be dropped")]
    [DataRow("CREATE TABLE t(a UNIQUE); DROP INDEX temp.sqlite_autoindex_t_1", "no such index: temp.sqlite_autoindex_t_1")]
    public void Run_Drop_IsSqliteError(string sql, string expected)
    {
        string error = ErrorOf(sql);

        Assert.AreEqual(expected, error);
    }

    [TestMethod]
    [DataRow("DROP TABLE IF EXISTS t; DROP INDEX IF EXISTS i; DROP VIEW IF EXISTS v; DROP TRIGGER IF EXISTS tr; SELECT 'ok'", "'ok'")]
    [DataRow("CREATE TABLE z(a); CREATE TEMP TABLE z(b); INSERT INTO main.z VALUES(1); DROP TABLE z; SELECT * FROM z", "1", DisplayName = "Observed: the TEMP table goes first")]
    [DataRow("CREATE TABLE t(a); CREATE INDEX \"o\" ON t(a); DROP INDEX O; SELECT 'dropped'", "'dropped'")]
    [DataRow("CREATE TABLE t(a UNIQUE); CREATE UNIQUE INDEX i ON t(a); DROP INDEX i; INSERT INTO t VALUES(1); INSERT INTO t VALUES(1)", "error: UNIQUE constraint failed: t.a", DisplayName = "The constraint's keys stay")]
    [DataRow("CREATE TABLE t(a); CREATE UNIQUE INDEX i ON t(a); DROP INDEX i; INSERT INTO t VALUES(1); INSERT INTO t VALUES(1); SELECT * FROM t", "1\n1")]
    [DataRow("CREATE TABLE t(id INTEGER PRIMARY KEY AUTOINCREMENT); INSERT INTO t DEFAULT VALUES; DROP TABLE t; SELECT * FROM sqlite_sequence", "", DisplayName = "autoinc.html: its sequence goes too")]
    public void Run_Drop_RemovesTheObject(string sql, string expected)
    {
        string transcript = Run(sql);

        Assert.AreEqual(expected, transcript);
    }
}
