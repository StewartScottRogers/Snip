using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Execution.Statements;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.UnitTests.Execution.Select;
using static Snip.Csvkit.Sql.UnitTests.Execution.Statements.StatementScripts;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>
/// <c>DELETE</c>: sqlite.org <c>lang_delete.html</c>, SQLite 3.50.4 documentation. Messages and rows were observed from the
/// sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlDeleteRunTests
{
    private const string Table = "CREATE TABLE t(a); INSERT INTO t VALUES(1),(2),(3),(4);";

    [TestMethod]
    [DataRow("DELETE FROM t WHERE a IN (SELECT a FROM t WHERE a > 2)", "1,1\n2,2", DisplayName = "A subquery sees the table whole")]
    [DataRow("DELETE FROM t AS x WHERE x.a = 1", "2,2\n3,3\n4,4")]
    [DataRow("DELETE FROM main.t WHERE main.t.a = 1", "2,2\n3,3\n4,4")]
    [DataRow("DELETE FROM t WHERE rowid = 2", "1,1\n3,3\n4,4")]
    [DataRow("DELETE FROM t WHERE EXISTS (SELECT 1 FROM t)", "")]
    [DataRow("DELETE FROM t", "")]
    public void Run_Delete_RemovesTheRowsWhereTrue(string sql, string expected)
    {
        string rows = RunAndDump(Table + sql, "t");

        Assert.AreEqual(expected, rows);
    }

    [TestMethod]
    [DataRow("DELETE FROM t WHERE nope", "no such column: nope")]
    [DataRow("DELETE FROM t WHERE t.nope", "no such column: t.nope")]
    [DataRow("DELETE FROM main.t WHERE x.a = 1", "no such column: x.a")]
    [DataRow("DELETE FROM t WHERE temp.t.a = 1", "no such column: temp.t.a")]
    [DataRow("DELETE FROM nope", "no such table: nope")]
    [DataRow("DELETE FROM t WHERE count(*)", "misuse of aggregate function count()")]
    [DataRow("DELETE FROM t RETURNING a", "RETURNING is not supported yet")]
    [DataRow("WITH x AS (SELECT 1) DELETE FROM t", "WITH is not supported yet")]
    public void Run_BadDelete_IsSqliteError(string sql, string expected)
    {
        string error = ErrorOf(Table + sql);

        Assert.AreEqual(expected, error);
    }

    [TestMethod]
    public void Run_EmptyTable_StillChecksNames()
    {
        string error = ErrorOf("CREATE TABLE e(a); DELETE FROM e WHERE nope = 1");

        Assert.AreEqual("no such column: nope", error);
    }

    [TestMethod]
    public void Execute_Delete_ReturnsRowsDeleted()
    {
        string changes = Changes(Table + "DELETE FROM t WHERE a < 3; DELETE FROM t");

        Assert.AreEqual("0 4 2 2", changes);
    }

    /// <summary>lang_with: a WITH's tables reach the WHERE's subqueries through the common table binder (observed).</summary>
    [TestMethod]
    public void Run_With_ReachesTheWhere()
    {
        SqlStatementExecutor database = new(
            new SqlCatalogue(),
            new SqlSelectEnvironment(new SqlCatalogue(), SqlFunctionRegistry.BuiltIn, StatementTime) { CommonTables = new FakeCommonTableBinder() });

        string rows = Run(database, "CREATE TABLE u(a); INSERT INTO u VALUES(1),(2); WITH x AS (SELECT 1 AS v) DELETE FROM u WHERE a IN (SELECT v FROM x); SELECT * FROM u");

        Assert.AreEqual("2", rows);
    }
}
