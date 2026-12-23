using static Snip.Csvkit.Sql.UnitTests.Execution.Statements.StatementScripts;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>
/// <c>UPDATE</c>: sqlite.org <c>lang_update.html</c> (SET, row values, WHERE, OR conflict), SQLite 3.50.4 documentation.
/// Rows are shown as <c>SELECT rowid, * FROM t</c> shows them; messages and rows were observed from the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlUpdateRunTests
{
    private const string Table = "CREATE TABLE t(a INTEGER, b TEXT); INSERT INTO t VALUES(1,'x'),(2,'y'),(3,'z');";

    [TestMethod]
    [DataRow("UPDATE t SET a = a + 10, b = a WHERE a > 1", "1,1,'x'\n2,12,'2'\n3,13,'3'", DisplayName = "Every SET reads the old row")]
    [DataRow("UPDATE t SET (a, b) = (5, 6) WHERE rowid = 1", "1,5,'6'\n2,2,'y'\n3,3,'z'")]
    [DataRow("UPDATE t SET (a, b) = (SELECT 7, 8) WHERE rowid = 2", "1,1,'x'\n2,7,'8'\n3,3,'z'")]
    [DataRow("UPDATE t SET (a, b) = (SELECT 7, 8 WHERE 0) WHERE rowid = 2", "1,1,'x'\n2,NULL,NULL\n3,3,'z'")]
    [DataRow("UPDATE t SET a = 1, a = 2 WHERE rowid = 3", "1,1,'x'\n2,2,'y'\n3,2,'z'", DisplayName = "The last SET of a column wins")]
    [DataRow("UPDATE t SET (a, a) = (1, 2) WHERE rowid = 3", "1,1,'x'\n2,2,'y'\n3,2,'z'")]
    [DataRow("UPDATE t SET rowid = 9 WHERE rowid = 3", "1,1,'x'\n2,2,'y'\n9,3,'z'")]
    [DataRow("UPDATE t AS x SET a = x.a + 1 WHERE x.rowid = 1", "1,2,'x'\n2,2,'y'\n3,3,'z'")]
    [DataRow("UPDATE t SET a = (SELECT a FROM t WHERE b = 'z') WHERE rowid = 2", "1,1,'x'\n2,3,'y'\n3,3,'z'")]
    [DataRow("UPDATE t SET a = 2 WHERE a IS NULL", "1,1,'x'\n2,2,'y'\n3,3,'z'")]
    [DataRow("UPDATE t SET b = NULL", "1,1,NULL\n2,2,NULL\n3,3,NULL")]
    public void Run_Update_ChangesTheRowsWhereTrue(string sql, string expected)
    {
        string rows = RunAndDump(Table + sql, "t");

        Assert.AreEqual(expected, rows);
    }

    [TestMethod]
    [DataRow("UPDATE t SET nope = 1", "no such column: nope")]
    [DataRow("UPDATE t SET a = nope", "no such column: nope")]
    [DataRow("UPDATE t SET nope = nocol", "no such column: nocol", DisplayName = "Observed: a SET's value is checked before its column")]
    [DataRow("UPDATE nope SET (a, b) = (1, 2, 3)", "2 columns assigned 3 values")]
    [DataRow("UPDATE t SET a = nocol, nope = 1", "no such column: nocol")]
    [DataRow("UPDATE t SET (a, b) = (nocol, 2, 3)", "2 columns assigned 3 values")]
    [DataRow("UPDATE t SET a = 1 WHERE nope", "no such column: nope")]
    [DataRow("UPDATE nope SET a = 1", "no such table: nope")]
    [DataRow("UPDATE t SET (a, b) = (5)", "2 columns assigned 1 values")]
    [DataRow("UPDATE t SET (a, b) = (1, 2, 3)", "2 columns assigned 3 values")]
    [DataRow("UPDATE t SET (a, b) = (SELECT 1)", "2 columns assigned 1 values")]
    [DataRow("UPDATE t SET a = (SELECT a, a FROM t)", "sub-select returns 2 columns - expected 1")]
    [DataRow("UPDATE t SET oid = 1 WHERE rowid = 3", "UNIQUE constraint failed: t.rowid")]
    [DataRow("UPDATE t AS x SET a = t.a WHERE 1", "no such column: t.a")]
    [DataRow("UPDATE t SET a = count(*)", "misuse of aggregate function count()")]
    [DataRow("WITH x AS (SELECT 1) UPDATE t SET a = 1", "WITH is not supported yet")]
    [DataRow("UPDATE t SET rowid = NULL", "datatype mismatch")]
    public void Run_BadUpdate_IsSqliteError(string sql, string expected)
    {
        string error = ErrorOf(Table + sql);

        Assert.AreEqual(expected, error);
    }

    /// <summary>Observed: each row is checked against the table as earlier rows left it, under each resolution.</summary>
    [TestMethod]
    public void Run_UniqueColumn_IsCheckedRowByRow()
    {
        string rows = RunAndDump(
            "CREATE TABLE t(a UNIQUE); INSERT INTO t VALUES(1),(2),(3); UPDATE t SET a = a + 1; UPDATE OR IGNORE t SET a = a + 1;"
            + "UPDATE OR REPLACE t SET a = 3 WHERE a = 2; UPDATE OR FAIL t SET a = a - 1",
            "t");

        Assert.AreEqual("error: UNIQUE constraint failed: t.a\n1,0\n2,2\n3,3", rows);
    }

    [TestMethod]
    public void Run_IntegerPrimaryKey_MovesTheRow()
    {
        string rows = RunAndDump(
            "CREATE TABLE t(id INTEGER PRIMARY KEY, b); INSERT INTO t VALUES(1,'x'),(2,'y'); UPDATE t SET id = 2 WHERE id = 1;"
            + "UPDATE t SET id = NULL WHERE id = 1; UPDATE t SET id = 'a' WHERE id = 1; UPDATE t SET id = '5' WHERE id = 1;"
            + "UPDATE OR REPLACE t SET id = 2 WHERE id = 5",
            "t");

        Assert.AreEqual("error: UNIQUE constraint failed: t.id\nerror: datatype mismatch\nerror: datatype mismatch\n2,2,'x'", rows);
    }

    [TestMethod]
    [DataRow("CREATE TABLE nn(a NOT NULL ON CONFLICT REPLACE DEFAULT 'd', b); INSERT INTO nn VALUES(1, 1); UPDATE nn SET a = NULL", "nn", "1,'d',1")]
    [DataRow("CREATE TABLE r(a UNIQUE, b); INSERT INTO r VALUES(1,1),(2,2),(3,3); UPDATE OR REPLACE r SET a = a + 1 WHERE a < 3", "r", "1,2,1\n3,3,3", DisplayName = "A row REPLACE deleted is not written")]
    public void Run_Conflict_IsResolved(string sql, string table, string expected)
    {
        string rows = RunAndDump(sql, table);

        Assert.AreEqual(expected, rows);
    }

    [TestMethod]
    public void Execute_Update_ReturnsRowsWritten()
    {
        string changes = Changes("CREATE TABLE t(a UNIQUE); INSERT INTO t VALUES(1),(2),(5); UPDATE t SET a = a WHERE a > 1; UPDATE OR IGNORE t SET a = a + 1");

        Assert.AreEqual("0 3 2 2", changes);
    }
}
