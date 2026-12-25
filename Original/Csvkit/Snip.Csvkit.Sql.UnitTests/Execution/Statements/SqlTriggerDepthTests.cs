using System.Text;
using Snip.Csvkit.Sql.Execution.Statements;
using Snip.Csvkit.Sql.Session;
using static Snip.Csvkit.Sql.UnitTests.Execution.Statements.StatementScripts;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>
/// Triggers as a hostile database file may have them: chains that only the depth limit ends (sqlite.org <c>limits.html</c> section
/// 10), and texts that are no trigger. The limit and its error are observed from the pinned sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlTriggerDepthTests
{
    [TestMethod]
    public void Execute_AsManyTriggersAsSqliteAllows_RunsThemAll()
    {
        SqlSession session = SessionWithChain(SqlTriggerProgram.MaximumDepth, 900);

        session.Execute("INSERT INTO t0 VALUES (0)");

        Assert.AreEqual(100L, session.Execute("SELECT a FROM t100").Rows.Single()[0].Integer);
    }

    [TestMethod]
    [DataRow(101)]
    [DataRow(400)]
    public void Execute_LongerChain_IsSqlitesErrorAndUndoesEveryTrigger(int length)
    {
        SqlSession session = SessionWithChain(length, 0);

        SqlException error = Assert.ThrowsExactly<SqlException>(() => session.Execute("INSERT INTO t0 VALUES (0)"));

        Assert.AreEqual("too many levels of trigger recursion", error.Message);
        Assert.AreEqual(PythonSqliteErrorClass.OperationalError, error.PythonClass);
        Assert.IsEmpty(session.Execute("SELECT a FROM t0 UNION ALL SELECT a FROM t1 UNION ALL SELECT a FROM t99").Rows);
    }

    [TestMethod]
    public void Execute_Raise_IsAnIntegrityError()
    {
        SqlSession session = new(TimeProvider.System);
        session.Execute("CREATE TABLE t(a)");
        session.Execute("CREATE TRIGGER r AFTER INSERT ON t BEGIN SELECT RAISE(ABORT, NULL); END");

        SqlException error = Assert.ThrowsExactly<SqlException>(() => session.Execute("INSERT INTO t VALUES (1)"));

        Assert.AreEqual(string.Empty, error.Message);
        Assert.AreEqual(PythonSqliteErrorClass.IntegrityError, error.PythonClass);
    }

    /// <summary>SQLite could not have made any of these, or Snip does not know the SQL; a write that might fire one is refused.</summary>
    [TestMethod]
    [DataRow("t", "CREATE TRIGGER r INSTEAD OF INSERT ON t BEGIN SELECT 1; END", "table t")]
    [DataRow("t", "CREATE TRIGGER r AFTER DELETE ON t BEGIN SELECT row_number() OVER (); END", "table t")]
    [DataRow("t", "CREATE TABLE r(a)", "table t")]
    [DataRow("t", "CREATE TRIGGER r AFTER INSERT ON t BEGIN SELECT 1; END; SELECT 1", "table t")]
    [DataRow("v", "CREATE TRIGGER r AFTER INSERT ON v BEGIN SELECT 1; END", "view v")]
    public void Execute_WriteWithATriggerThatCannotRun_IsRefused(string name, string text, string refused)
    {
        SqlStatementExecutor database = NewDatabase();
        Run(database, "CREATE TABLE t(a); CREATE VIEW v AS SELECT a FROM t");
        SqlTableOrView on = database.Catalogue.FindTableOrView(new(null, name))!;
        database.Catalogue.AddTrigger(new SqlTrigger("main", "r", on, name, text));

        string transcript = Run(database, $"INSERT INTO {name} VALUES (1); INSERT INTO {name} SELECT 1 WHERE 0; SELECT * FROM t");

        Assert.AreEqual($"error: cannot write to {refused}: Snip does not run its trigger r", transcript);
    }

    // The last trigger's value nests as deeply as asked, so that it runs on what stack the chain leaves.
    private static SqlSession SessionWithChain(int length, int nesting)
    {
        SqlSession session = new(TimeProvider.System);
        StringBuilder value = new("new.a + 1");
        for (int level = 0; level < nesting; level++)
        {
            value.Insert(0, '(').Append(" + 0)");
        }

        session.Execute("CREATE TABLE t0(a)");
        for (int index = 1; index <= length; index++)
        {
            session.Execute($"CREATE TABLE t{index}(a)");
            session.Execute($"CREATE TRIGGER r{index} AFTER INSERT ON t{index - 1} BEGIN INSERT INTO t{index} VALUES ({(index == length ? value.ToString() : "new.a + 1")}); END");
        }

        return session;
    }
}
