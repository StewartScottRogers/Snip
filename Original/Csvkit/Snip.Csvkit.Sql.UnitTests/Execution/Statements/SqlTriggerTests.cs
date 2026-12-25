using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Execution.Statements;
using static Snip.Csvkit.Sql.UnitTests.Execution.Statements.StatementScripts;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>
/// Triggers a database file brought whose text Snip cannot read (ADR-0429): listed, dropped (<c>lang_droptrigger.html</c>, SQLite
/// 3.50.4), and never run, so a write to their table is refused. What DROP does was observed from the sqlite3 3.50.4 shell; the refusals are Snip's.
/// </summary>
[TestClass]
public sealed class SqlTriggerTests
{
    private const string Refusal = "cannot write to table t: Snip does not run its trigger r";
    private const string Names = "SELECT name FROM sqlite_schema WHERE type = 'trigger'";
    private const string Rows = "SELECT a, b FROM t";

    [TestMethod]
    [DataRow("INSERT INTO t VALUES (9, 9)")]
    [DataRow("INSERT INTO T DEFAULT VALUES")]
    [DataRow("INSERT INTO main.t SELECT a + 5, b FROM t")]
    [DataRow("UPDATE t SET b = 9")]
    [DataRow("UPDATE t SET a = a", DisplayName = "The rows would stay the same")]
    [DataRow("UPDATE t SET b = u.c FROM u")]
    [DataRow("DELETE FROM t WHERE a = 1")]
    [DataRow("DELETE FROM t RETURNING a")]
    [DataRow("REPLACE INTO t VALUES (1, 9)")]
    [DataRow("INSERT OR REPLACE INTO t VALUES (1, 9)")]
    [DataRow("INSERT INTO t VALUES (1, 9) ON CONFLICT (a) DO UPDATE SET b = 9")]
    [DataRow("INSERT INTO t VALUES (1, 9) ON CONFLICT DO NOTHING", DisplayName = "Observed: a BEFORE INSERT trigger runs for a row then skipped")]
    [DataRow("INSERT OR IGNORE INTO t VALUES (1, 9)", DisplayName = "Observed: here too")]
    [DataRow("INSERT OR FAIL INTO t VALUES (9, 9)")]
    [DataRow("INSERT OR ROLLBACK INTO t VALUES (9, 9)")]
    public void Execute_WriteToATableWithATrigger_IsRefusedAndChangesNothing(string sql)
    {
        SqlStatementExecutor database = DatabaseWithTriggers();

        string transcript = Run(database, $"{sql}; {Rows}");

        Assert.AreEqual($"error: {Refusal}\n1,1\n2,2", transcript);
    }

    /// <summary>Observed: none of these runs a trigger on t.</summary>
    [TestMethod]
    [DataRow("SELECT a FROM t", "1\n2")]
    [DataRow("UPDATE t SET b = 9 WHERE a = 77", "")]
    [DataRow("UPDATE t SET b = u.c FROM u WHERE a = 77", "")]
    [DataRow("DELETE FROM t WHERE a = 77", "")]
    [DataRow("INSERT INTO t SELECT 9, 9 WHERE 0", "")]
    [DataRow("INSERT INTO u SELECT a FROM t; SELECT * FROM u", "7\n1\n2")]
    [DataRow("CREATE INDEX i ON t(b); DROP INDEX i", "")]
    [DataRow("CREATE TEMP TABLE t(a); INSERT INTO t VALUES (1); SELECT * FROM t", "1", DisplayName = "Another table of the name")]
    [DataRow("CREATE TABLE r(a); INSERT INTO r VALUES (1); DROP TABLE r; " + Names, "'r'\n'odd \"name'\n's'", DisplayName = "A table of a trigger's name")]
    public void Execute_NoRowOfTheTableIsWritten_IsNotRefused(string sql, string expected)
    {
        Assert.AreEqual(expected, Run(DatabaseWithTriggers(), sql));
    }

    [TestMethod]
    [DataRow("DROP TRIGGER r", "'odd \"name'\n's'")]
    [DataRow("DROP TRIGGER IF EXISTS main.R", "'odd \"name'\n's'")]
    [DataRow("DROP TRIGGER [ODD \"NAME]", "'r'\n's'")]
    [DataRow("DROP TRIGGER 's'", "'r'\n'odd \"name'")]
    [DataRow("DROP TABLE t", "'s'")]
    [DataRow("DROP VIEW v", "'r'\n'odd \"name'")]
    [DataRow("DROP TRIGGER IF EXISTS temp.r", "'r'\n'odd \"name'\n's'")]
    [DataRow("DROP TRIGGER temp.r", "error: no such trigger: temp.r\n'r'\n'odd \"name'\n's'")]
    [DataRow("DROP TRIGGER zz.r", "error: no such trigger: zz.r\n'r'\n'odd \"name'\n's'")]
    [DataRow("DROP TRIGGER t", "error: no such trigger: t\n'r'\n'odd \"name'\n's'")]
    [DataRow("DROP TRIGGER r; DROP TRIGGER r", "error: no such trigger: r\n'odd \"name'\n's'")]
    [DataRow("BEGIN; DROP TRIGGER r; ROLLBACK", "'r'\n'odd \"name'\n's'")]
    [DataRow("BEGIN; DROP TABLE t; DROP VIEW v; ROLLBACK", "'r'\n'odd \"name'\n's'")]
    [DataRow("SAVEPOINT a; DROP TRIGGER r; ROLLBACK TO a; RELEASE a", "'r'\n'odd \"name'\n's'")]
    [DataRow("SAVEPOINT a; DROP TRIGGER r; RELEASE a", "'odd \"name'\n's'")]
    public void Execute_Drop_LeavesSqlitesTriggers(string sql, string expected)
    {
        Assert.AreEqual(expected, Run(DatabaseWithTriggers(), $"{sql}; {Names}"));
    }

    /// <summary>The table is held to its triggers exactly as long as it has one.</summary>
    [TestMethod]
    [DataRow("DROP TRIGGER r", "error: cannot write to table t: Snip does not run its trigger odd \"name")]
    [DataRow("DROP TRIGGER r; DROP TRIGGER \"odd \"\"name\"", "")]
    [DataRow("BEGIN; DROP TRIGGER r; DROP TRIGGER \"odd \"\"name\"; DELETE FROM t; ROLLBACK", "error: " + Refusal)]
    [DataRow("SAVEPOINT a; DROP TRIGGER r; DROP TRIGGER \"odd \"\"name\"; SAVEPOINT b; DELETE FROM t; ROLLBACK TO b", "")]
    [DataRow("SAVEPOINT a; DROP TRIGGER r; DROP TRIGGER \"odd \"\"name\"; DELETE FROM t; ROLLBACK TO a", "error: " + Refusal)]
    [DataRow("DROP TABLE t; CREATE TABLE t(a, b)", "")]
    public void Execute_WriteAfterADrop_IsRefusedOnlyWhileATriggerIsLeft(string drops, string expected)
    {
        Assert.AreEqual(expected, Run(DatabaseWithTriggers(), $"{drops}; INSERT INTO t VALUES (9, 9)"));
    }

    [TestMethod]
    public void Execute_RefusedInATransaction_LeavesItOpenWithItsOtherChanges()
    {
        SqlStatementExecutor database = DatabaseWithTriggers();

        string transcript = Run(database, "BEGIN; INSERT INTO u VALUES (8); INSERT OR ROLLBACK INTO t VALUES (9, 9); COMMIT; SELECT * FROM u");

        Assert.AreEqual($"error: {Refusal}\n7\n8", transcript);
    }

    [TestMethod]
    public void AddTrigger_RolledBack_LeavesTheTableWithoutIt()
    {
        SqlStatementExecutor database = NewDatabase();
        Run(database, "CREATE TABLE t(a); BEGIN");
        AddTrigger(database, "r", "t");

        string transcript = Run(database, $"ROLLBACK; {Names}; INSERT INTO t VALUES (1); DROP TRIGGER r");

        Assert.AreEqual("error: no such trigger: r", transcript);
    }

    [TestMethod]
    public void Select_SchemaTable_ListsATriggerWithNoRootPage()
    {
        string transcript = Run(DatabaseWithTriggers(), "SELECT * FROM sqlite_schema WHERE name = 'r'");

        Assert.AreEqual("'trigger','r','T',0,'the text of r'", transcript);
    }

    /// <summary>The names come from a file that is not trusted, and the message may go to a terminal.</summary>
    [TestMethod]
    public void Execute_NamesHoldControlCharacters_MessageShowsThemEscaped()
    {
        SqlStatementExecutor database = NewDatabase();
        Run(database, "CREATE TABLE \"a\u001b[2Jé\"(a)");
        AddTrigger(database, "r\n\u0000\u009b", "a\u001b[2Jé");

        string error = ErrorOf(database, "INSERT INTO \"a\u001b[2Jé\" VALUES (1)");

        Assert.AreEqual("cannot write to table a\\u001B[2Jé: Snip does not run its trigger r\\u000A\\u0000\\u009B", error);
    }

    [TestMethod]
    [DataRow("DROP TRIGGER lost")]
    [DataRow("DROP TRIGGER IF EXISTS LOST")]
    [DataRow("DROP TRIGGER IF EXISTS main.lost")]
    public void Execute_DropOfATriggerThatCouldNotBeLoaded_SaysSo(string sql)
    {
        SqlStatementExecutor database = DatabaseWithTriggers();
        database.Catalogue.NoteUnloadedTrigger("lost");

        StringAssert.Matches(ErrorOf(database, sql), new("^cannot drop trigger (lost|LOST), which Snip could not load from the database file$"));
        Assert.AreEqual("no such trigger: temp.lost", ErrorOf(database, "DROP TRIGGER temp.lost"));
    }

    private static SqlStatementExecutor DatabaseWithTriggers()
    {
        SqlStatementExecutor database = NewDatabase();
        Run(database, "CREATE TABLE t(a UNIQUE, b); INSERT INTO t VALUES (1, 1), (2, 2); CREATE TABLE u(c); INSERT INTO u VALUES (7); CREATE VIEW v AS SELECT a FROM t; BEGIN");
        AddTrigger(database, "r", "T");
        AddTrigger(database, "odd \"name", "t");
        AddTrigger(database, "s", "v");
        Run(database, "COMMIT");
        return database;
    }

    private static void AddTrigger(SqlStatementExecutor database, string name, string table)
    {
        SqlTableOrView on = database.Catalogue.FindTableOrView(new SqlQualifiedName(null, table))!;
        database.Catalogue.AddTrigger(new SqlTrigger(on.Schema, name, on, table, $"the text of {name}"));
    }
}
