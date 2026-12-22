using Snip.Csvkit.Sql.Session;
using Snip.Csvkit.Sqlite.Connections;

namespace Snip.Csvkit.Sqlite.UnitTests.Connections;

/// <summary>What counts as a change to a database: a missed one would lose the user's work, a false one would write after a query.</summary>
[TestClass]
public sealed class SessionContentsTests
{
    private const string Setup =
        "CREATE TABLE t(a, b DEFAULT 7); CREATE INDEX i ON t(a); CREATE TABLE auto(id INTEGER PRIMARY KEY AUTOINCREMENT);"
        + "INSERT INTO t VALUES (1, 'x'), (2.0, x'00ff'), (0.0, NULL); INSERT INTO auto VALUES (5)";

    [TestMethod]
    [DataRow("INSERT INTO t(a) VALUES (1)")]
    [DataRow("INSERT INTO auto VALUES (1); DELETE FROM auto WHERE id = 5")]
    [DataRow("UPDATE t SET a = 9 WHERE a = 1")]
    [DataRow("UPDATE t SET a = 1.0 WHERE a = 1")]
    [DataRow("UPDATE t SET a = 2 WHERE a = 2")]
    [DataRow("UPDATE t SET a = 2.5 WHERE a = 2")]
    [DataRow("UPDATE t SET b = 'X' WHERE a = 1")]
    [DataRow("UPDATE t SET b = x'00fe' WHERE a = 2")]
    [DataRow("UPDATE t SET b = '' WHERE b IS NULL")]
    [DataRow("UPDATE t SET rowid = 10 WHERE a = 1")]
    [DataRow("DELETE FROM t WHERE a = 1")]
    [DataRow("DELETE FROM t")]
    [DataRow("INSERT INTO auto VALUES (9); DELETE FROM auto WHERE id = 9")]
    [DataRow("CREATE TABLE u(a)")]
    [DataRow("DROP TABLE auto")]
    [DataRow("CREATE UNIQUE INDEX j ON t(a)")]
    [DataRow("DROP INDEX i")]
    [DataRow("DROP INDEX i; CREATE INDEX i ON t(b)")]
    [DataRow("DROP INDEX i; CREATE INDEX i ON t(a) ")]
    public void IsSameAs_AfterAChange_IsFalse(string statements)
    {
        // The last case only moves i after the other objects, which sqlite_schema lists in order.
        Assert.IsFalse(IsUnchangedBy(statements));
    }

    [TestMethod]
    [DataRow("SELECT * FROM t; SELECT count(*) FROM auto")]
    [DataRow("UPDATE t SET a = 9 WHERE a = 77")]
    [DataRow("UPDATE t SET a = a, b = b")]
    [DataRow("DELETE FROM t WHERE a = 77")]
    [DataRow("INSERT INTO t VALUES (3, 3); DELETE FROM t WHERE a = 3")]
    [DataRow("CREATE TABLE u(a); DROP TABLE u")]
    [DataRow("CREATE TABLE IF NOT EXISTS t(z)")]
    [DataRow("BEGIN; DELETE FROM t; DROP TABLE t; ROLLBACK")]
    [DataRow("CREATE TEMP TABLE u(a); INSERT INTO u VALUES (1)")]
    public void IsSameAs_AfterWhatLeavesItAsItWas_IsTrue(string statements)
    {
        Assert.IsTrue(IsUnchangedBy(statements));
    }

    private static bool IsUnchangedBy(string statements)
    {
        SqlSession session = new(TimeProvider.System);
        Run(session, Setup);
        SessionContents before = SessionContents.Of(session);
        Run(session, statements);
        return SessionContents.Of(session).IsSameAs(before);
    }

    private static void Run(SqlSession session, string statements)
    {
        Array.ForEach(statements.Split(';'), statement => session.Execute(statement));
        session.Commit();
    }
}
