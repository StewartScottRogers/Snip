using static Snip.Csvkit.Sql.UnitTests.Execution.Statements.StatementScripts;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>
/// <c>INSERT</c>: sqlite.org <c>lang_insert.html</c> (VALUES, SELECT, DEFAULT VALUES, column lists), <c>lang_createtable.html</c>
/// 3.2 (DEFAULT) and 3.5 (rowids, INTEGER PRIMARY KEY), SQLite 3.50.4 documentation. Rows are shown as
/// <c>SELECT rowid, * FROM t</c> shows them; messages and rows were observed from the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlInsertRunTests
{
    private const string Table = "CREATE TABLE t(a INTEGER, b TEXT, c DEFAULT 'd');";

    [TestMethod]
    [DataRow("INSERT INTO t(x) VALUES(1)", "table t has no column named x")]
    [DataRow("INSERT INTO t VALUES(1)", "table t has 3 columns but 1 values were supplied")]
    [DataRow("INSERT INTO t VALUES(1,2,3,4)", "table t has 3 columns but 4 values were supplied")]
    [DataRow("INSERT INTO t(a) VALUES(1,2)", "2 values for 1 columns")]
    [DataRow("INSERT INTO t(a,b) VALUES(1)", "1 values for 2 columns")]
    [DataRow("INSERT INTO t(a) SELECT 1, 2", "2 values for 1 columns")]
    [DataRow("INSERT INTO t SELECT 1", "table t has 3 columns but 1 values were supplied")]
    [DataRow("INSERT INTO t VALUES(1,2,3),(4,5)", "all VALUES must have the same number of terms")]
    [DataRow("INSERT INTO nope VALUES(1)", "no such table: nope")]
    [DataRow("INSERT INTO nope.t VALUES(1)", "no such table: nope.t")]
    [DataRow("INSERT INTO main.tt VALUES(1)", "no such table: main.tt")]
    [DataRow("INSERT INTO t(rowid, a) VALUES(9.5, 'x')", "datatype mismatch")]
    [DataRow("INSERT INTO t(rowid, a) VALUES('abc', 'x')", "datatype mismatch")]
    [DataRow("INSERT INTO t(rowid, a) VALUES(x'31', 1)", "datatype mismatch")]
    [DataRow("INSERT INTO t(rowid, a) VALUES(1e30, 1)", "datatype mismatch")]
    [DataRow("INSERT INTO t VALUES(1, 2, 3) ON CONFLICT DO NOTHING", "upsert (ON CONFLICT DO) is not supported yet")]
    [DataRow("INSERT INTO t VALUES(1, 2, 3) RETURNING a", "RETURNING is not supported yet")]
    public void Run_BadInsert_IsSqliteError(string sql, string expected)
    {
        string error = ErrorOf(Table + sql);

        Assert.AreEqual(expected, error);
    }

    /// <summary>
    /// lang_createtable 3.5: a rowid given is stored as an INTEGER column stores it (observed: <c>'8'</c>, <c>9.0</c>,
    /// <c>' 12 '</c>, <c>'1e1'</c>); NULL or none takes one more than the largest. A repeated column takes its first value.
    /// </summary>
    [TestMethod]
    public void Run_Rows_TakeRowidsAndDefaults()
    {
        string rows = RunAndDump(
            Table + "INSERT INTO t(a, A) VALUES(1, 2); INSERT INTO t(rowid, a) VALUES(7, '5'); INSERT INTO t(oid, a) VALUES('8', 6.0);"
            + "INSERT INTO t(_rowid_, a) VALUES(9.0, 'x'); INSERT INTO t(rowid, a) VALUES(NULL, 'n'); INSERT INTO t DEFAULT VALUES",
            "t");

        Assert.AreEqual("1,1,NULL,'d'\n7,5,NULL,'d'\n8,6,NULL,'d'\n9,'x',NULL,'d'\n10,'n',NULL,'d'\n11,NULL,NULL,'d'", rows);
    }

    [TestMethod]
    [DataRow("CREATE TABLE t(a); INSERT INTO t(rowid,a) VALUES(' 12 ',1); INSERT INTO t(rowid,a) VALUES('1e1',1)", "10,1\n12,1")]
    [DataRow("CREATE TABLE t(a); INSERT INTO t VALUES(1),(2); INSERT INTO t SELECT a + 10 FROM t", "1,1\n2,2\n3,11\n4,12", DisplayName = "lang_insert: the SELECT is read whole first")]
    [DataRow("CREATE TABLE u(id INTEGER PRIMARY KEY, a); INSERT INTO u VALUES(1,'x'); INSERT INTO u VALUES('2', 'z'); INSERT INTO u VALUES(NULL,'n'); INSERT INTO u(a) VALUES('m')", "1,1,'x'\n2,2,'z'\n3,3,'n'\n4,4,'m'", DisplayName = "3.5: an INTEGER PRIMARY KEY is the rowid")]
    [DataRow("CREATE TABLE u(id INTEGER PRIMARY KEY, b); INSERT INTO u VALUES(-3,'n'); INSERT INTO u(b) VALUES('a')", "-3,-3,'n'\n-2,-2,'a'")]
    [DataRow("CREATE TABLE u(id INTEGER PRIMARY KEY, a); INSERT INTO u VALUES(9223372036854775807,'max'); INSERT INTO u(a) VALUES('next')", "1,1,'next'\n9223372036854775807,9223372036854775807,'max'", DisplayName = "3.5: past the largest rowid, an unused one (SQLite picks at random)")]
    [DataRow("CREATE TABLE u(id INTEGER PRIMARY KEY, a); INSERT INTO u VALUES(1, 'x'), (9223372036854775807,'max'); INSERT INTO u(a) VALUES('next')", "1,1,'x'\n2,2,'next'\n9223372036854775807,9223372036854775807,'max'")]
    [DataRow("CREATE TABLE u(id INTEGER, a, PRIMARY KEY(id DESC)); INSERT INTO u(a) VALUES('x')", "1,1,'x'", DisplayName = "Observed: a table PRIMARY KEY DESC is an alias")]
    [DataRow("CREATE TABLE u(id INTEGER PRIMARY KEY DESC, a); INSERT INTO u VALUES('x', 1)", "1,'x',1", DisplayName = "Observed: a column PRIMARY KEY DESC is not")]
    [DataRow("CREATE TABLE u(id INTEGER(5) PRIMARY KEY, a); INSERT INTO u VALUES('x', 1)", "1,'x',1", DisplayName = "Observed: nor is INTEGER(5)")]
    [DataRow("CREATE TABLE \"T x\"(a); INSERT INTO \"t X\" VALUES(1); INSERT INTO main.\"T X\" VALUES(2)", "1,1\n2,2", DisplayName = "Observed: names ignore ASCII case")]
    public void Run_Insert_StoresTheRows(string sql, string expected)
    {
        string table = sql[(sql.IndexOf("TABLE ", StringComparison.Ordinal) + 6)..sql.IndexOf('(', StringComparison.Ordinal)];

        string rows = RunAndDump(sql, table.Trim('"'));

        Assert.AreEqual(expected, rows);
    }

    [TestMethod]
    [DataRow("CREATE TABLE u(id INTEGER PRIMARY KEY, a); INSERT INTO u VALUES('x', 1)", "datatype mismatch")]
    [DataRow("CREATE TABLE w2(id INTEGER, a, PRIMARY KEY(id)); INSERT INTO w2 VALUES('x', 1)", "datatype mismatch")]
    [DataRow("CREATE TABLE w5(\"id\" integer primary key, a); INSERT INTO w5 VALUES('x', 1)", "datatype mismatch")]
    [DataRow("CREATE TABLE t(a DEFAULT (count(*))); INSERT INTO t DEFAULT VALUES", "unknown function: count()", DisplayName = "Observed: raised when the DEFAULT is used")]
    [DataRow("CREATE TABLE t(a DEFAULT (timediff(*))); INSERT INTO t DEFAULT VALUES", "unknown function: timediff()", DisplayName = "Observed")]
    [DataRow("CREATE TABLE t(a DEFAULT (nofunc(1))); INSERT INTO t DEFAULT VALUES", "unknown function: nofunc()")]
    [DataRow("CREATE TABLE t(a DEFAULT (abs(-9223372036854775808))); INSERT INTO t DEFAULT VALUES", "integer overflow")]
    [DataRow("CREATE TABLE t(a); INSERT INTO t VALUES(nope)", "no such column: nope")]
    public void Run_BadValue_IsSqliteError(string sql, string expected)
    {
        string error = ErrorOf(sql);

        Assert.AreEqual(expected, error);
    }

    /// <summary>lang_createtable 3.2, observed: a DEFAULT is stored with the column's affinity; CURRENT_DATE is the statement's date.</summary>
    [TestMethod]
    public void Run_DefaultValues_AreStoredWithAffinity()
    {
        string transcript = Run(
            "CREATE TABLE t(a TEXT DEFAULT 5, b INTEGER DEFAULT '7', c DEFAULT (1+1), d DEFAULT -3, e DEFAULT CURRENT_DATE, f DEFAULT abc, g DEFAULT TRUE, h DEFAULT x'00', i REAL DEFAULT 2, j DEFAULT (date(*)));"
            + "INSERT INTO t DEFAULT VALUES; SELECT * FROM t");

        Assert.AreEqual("'5',7,2,-3,'2026-12-18','abc',1,X'00',2.0,'2026-12-18'", transcript);
    }

    [TestMethod]
    public void Run_With_ReachesTheSelect()
    {
        string error = ErrorOf("CREATE TABLE t(a); WITH x AS (SELECT 1) INSERT INTO t SELECT * FROM x");

        Assert.AreEqual("WITH is not supported yet", error);
    }

    [TestMethod]
    [DataRow("CREATE TABLE t(a); INSERT INTO t VALUES(1),(2); INSERT INTO t SELECT a FROM t; INSERT OR IGNORE INTO t VALUES(1); CREATE TABLE u(x)", "0 2 2 1 0", DisplayName = "lang_corefunc changes(), observed")]
    [DataRow("CREATE TABLE t(a UNIQUE); INSERT INTO t VALUES(1); INSERT OR IGNORE INTO t VALUES(1),(2)", "0 1 1")]
    public void Execute_Insert_ReturnsRowsWritten(string sql, string expected)
    {
        string changes = Changes(sql);

        Assert.AreEqual(expected, changes);
    }
}
