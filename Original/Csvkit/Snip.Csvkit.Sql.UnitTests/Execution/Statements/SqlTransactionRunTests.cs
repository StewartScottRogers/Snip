using static Snip.Csvkit.Sql.UnitTests.Execution.Statements.StatementScripts;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>
/// Transactions: sqlite.org <c>lang_transaction.html</c> and <c>lang_savepoint.html</c>, SQLite 3.50.4 documentation.
/// Messages and the rows left were observed from the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlTransactionRunTests
{
    [TestMethod]
    [DataRow("COMMIT", "cannot commit - no transaction is active")]
    [DataRow("END", "cannot commit - no transaction is active")]
    [DataRow("ROLLBACK", "cannot rollback - no transaction is active")]
    [DataRow("BEGIN; BEGIN", "cannot start a transaction within a transaction")]
    [DataRow("BEGIN; COMMIT; COMMIT", "cannot commit - no transaction is active")]
    [DataRow("ROLLBACK TO x", "no such savepoint: x")]
    [DataRow("RELEASE x", "no such savepoint: x")]
    [DataRow("BEGIN; ROLLBACK TO x", "no such savepoint: x")]
    [DataRow("SAVEPOINT a; BEGIN", "cannot start a transaction within a transaction")]
    [DataRow("SAVEPOINT a; RELEASE a; COMMIT", "cannot commit - no transaction is active", DisplayName = "Releasing the SAVEPOINT that began it commits")]
    [DataRow("SAVEPOINT a; SAVEPOINT b; ROLLBACK TO a; RELEASE b", "no such savepoint: b", DisplayName = "ROLLBACK TO forgets later savepoints")]
    public void Run_Transaction_IsSqliteError(string sql, string expected)
    {
        string error = ErrorOf(sql);

        Assert.AreEqual(expected, error);
    }

    /// <summary>lang_transaction: ROLLBACK restores the catalogue and the rows, DDL included.</summary>
    [TestMethod]
    public void Run_Rollback_RestoresCatalogueAndRows()
    {
        string transcript = Run(
            "CREATE TABLE t(a); BEGIN; INSERT INTO t VALUES(1); CREATE TABLE u(b); ROLLBACK; SELECT 'r0', * FROM t; SELECT * FROM u;"
            + "BEGIN; INSERT INTO t VALUES(1); DROP TABLE t; ROLLBACK; SELECT 'back', * FROM t;"
            + "INSERT INTO t VALUES(2); CREATE UNIQUE INDEX i ON t(a); BEGIN; DROP INDEX i; UPDATE t SET a = 3; DELETE FROM t; ROLLBACK;"
            + "SELECT 'kept', * FROM t; INSERT INTO t VALUES(2)");

        Assert.AreEqual("error: no such table: u\n'kept',2\nerror: UNIQUE constraint failed: t.a", transcript);
    }

    /// <summary>lang_savepoint, observed: nested savepoints, ROLLBACK TO keeps the savepoint, RELEASE of the outermost commits.</summary>
    [TestMethod]
    public void Run_Savepoints_UndoTheirOwnChanges()
    {
        string transcript = Run(
            "CREATE TABLE t(a);"
            + "SAVEPOINT a; INSERT INTO t VALUES(2); SAVEPOINT b; INSERT INTO t VALUES(3); ROLLBACK TO b; SELECT 'sp', * FROM t;"
            + "INSERT INTO t VALUES(4); ROLLBACK TO a; SELECT 'sp2', * FROM t; INSERT INTO t VALUES(41); RELEASE a; SELECT 'rel', * FROM t; COMMIT;"
            + "BEGIN; SAVEPOINT s; INSERT INTO t VALUES(5); RELEASE s; ROLLBACK; SELECT 'r', * FROM t;"
            + "BEGIN; SAVEPOINT s; INSERT INTO t VALUES(6); ROLLBACK TO s; ROLLBACK TO s; RELEASE s; COMMIT; SELECT 'r2', * FROM t;"
            + "SAVEPOINT a; SAVEPOINT b; SAVEPOINT a; INSERT INTO t VALUES(7); RELEASE a; SELECT 'still', * FROM t; ROLLBACK TO a; SELECT 'r3', * FROM t; RELEASE a;"
            + "SAVEPOINT a; INSERT INTO t VALUES(8); COMMIT; SELECT 'r4', * FROM t;"
            + "SAVEPOINT a; INSERT INTO t VALUES(9); ROLLBACK; SELECT 'r5', * FROM t;"
            + "SAVEPOINT \"Quoted Name\"; RELEASE 'quoted name'; BEGIN IMMEDIATE; COMMIT; BEGIN EXCLUSIVE TRANSACTION; END TRANSACTION; SELECT 'ok'");

        Assert.AreEqual(
            "'sp',2\n'rel',41\nerror: cannot commit - no transaction is active\n'r',41\n'r2',41\n'still',41\n'still',7\n'r3',41\n'r4',41\n'r4',8\n'r5',41\n'r5',8\n'ok'",
            transcript);
    }

    [TestMethod]
    public void Run_RollbackOfCreateIndex_RemovesItsKeys()
    {
        string transcript = Run("CREATE TABLE w(a); BEGIN; CREATE UNIQUE INDEX wi ON w(a); ROLLBACK; INSERT INTO w VALUES(1),(1); CREATE INDEX wi ON w(a); SELECT * FROM w");

        Assert.AreEqual("1\n1", transcript);
    }
}
