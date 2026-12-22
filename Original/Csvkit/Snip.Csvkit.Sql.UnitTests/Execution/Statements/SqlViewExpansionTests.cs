using Snip.Csvkit.Sql.Session;
using static Snip.Csvkit.Sql.UnitTests.Execution.Statements.StatementScripts;
using static Snip.Csvkit.Sql.UnitTests.Session.SessionQueries;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>
/// Views that read themselves, nest deeply or multiply end in an error, never in a stack overflow or an endless loop: a
/// database file may hold any. Observed from the sqlite3 3.50.4 shell unless a test says otherwise.
/// </summary>
[TestClass]
public sealed class SqlViewExpansionTests
{
    private const string TooLarge = "Expression tree is too large (maximum depth 1000)";

    [TestMethod]
    [DataRow("CREATE VIEW v AS SELECT * FROM v; SELECT * FROM v", "v")]
    [DataRow("CREATE VIEW a AS SELECT * FROM b; CREATE VIEW b AS SELECT * FROM a; SELECT * FROM b", "b")]
    [DataRow("CREATE VIEW a AS SELECT * FROM b; CREATE VIEW b AS SELECT * FROM c; CREATE VIEW c AS SELECT * FROM b; SELECT * FROM a", "b")]
    [DataRow("CREATE VIEW V1 AS SELECT * FROM v2; CREATE VIEW V2 AS SELECT * FROM v1; SELECT * FROM v1", "V1")]
    [DataRow("CREATE VIEW a(q) AS SELECT * FROM A; SELECT * FROM a", "a")]
    [DataRow("CREATE VIEW a AS SELECT (SELECT x FROM b) AS x; CREATE VIEW b AS SELECT x FROM a; SELECT * FROM a", "a")]
    [DataRow("CREATE VIEW a AS SELECT 1 AS x WHERE 1 IN a; SELECT * FROM a", "a")]
    [DataRow("CREATE TABLE t(x); CREATE VIEW a AS SELECT x FROM t WHERE EXISTS (SELECT 1 FROM a); SELECT * FROM a", "a", DisplayName = "Though no row would run the subquery")]
    public void Select_CircularView_IsAnError(string sql, string view)
    {
        string error = ErrorOf(NewDatabaseWithEveryStage(), sql);

        Assert.AreEqual($"view {view} is circularly defined", error);
    }

    /// <summary>The longest chain of each kind the shell takes, and one more.</summary>
    [TestMethod]
    [DataRow("SELECT 1 a", "SELECT (SELECT a FROM PREVIOUS) a", 500, "1")]
    [DataRow("SELECT 1+1+1+1+1+1+1+1+1+1 a", "SELECT (SELECT a FROM PREVIOUS) a", 495, "10")]
    [DataRow("SELECT 1 a", "SELECT 1+(1+(1+(SELECT a FROM PREVIOUS))) a", 200, "601")]
    [DataRow("SELECT 1 a", "SELECT 1 a WHERE 1 IN (SELECT a FROM PREVIOUS)", 500, "1")]
    [DataRow("SELECT 1 a", "SELECT 1 a WHERE 1 IN PREVIOUS", 499, "1")]
    public void Select_ViewsInSubqueries_RunToSqlitesLimit(string first, string next, int longest, string expected)
    {
        SqlSession session = SessionWithChain(first, next, longest + 1);

        Assert.AreEqual(expected, RowsOf(session, $"SELECT * FROM v{longest}"));
        Assert.AreEqual(TooLarge, Session.SessionQueries.ErrorOf(session, $"SELECT * FROM v{longest + 1}"));
    }

    /// <summary>The shell takes 1591 such views and crashes on 1592; here the limit is ADR-0178's 2500 levels, two a view.</summary>
    [TestMethod]
    public void Select_ViewsInFrom_RunToThisLibrarysLimit()
    {
        SqlSession session = SessionWithChain("SELECT 1 a", "SELECT a FROM PREVIOUS", 1250);

        Assert.AreEqual("1", RowsOf(session, "SELECT * FROM v1249"));
        Assert.AreEqual("parser stack overflow", Session.SessionQueries.ErrorOf(session, "SELECT * FROM v1250"));
    }

    /// <summary>The most stack this library's limit lets a chain of views take: DISTINCT, grouping, sorting and a subquery a view.</summary>
    [TestMethod]
    public void Select_BusyViewsToTheLimit_Answer()
    {
        SqlSession session = SessionWithChain("SELECT 1 a", "SELECT DISTINCT a FROM (SELECT * FROM PREVIOUS) x WHERE 1 GROUP BY 1 ORDER BY 1", 833);

        Assert.AreEqual("1", RowsOf(session, "SELECT * FROM v832"));
        Assert.AreEqual("parser stack overflow", Session.SessionQueries.ErrorOf(session, "SELECT * FROM v833"));
    }

    /// <summary>A view already measured is still held to the limit where a deeper place reads it.</summary>
    [TestMethod]
    public void Select_DeepViewReadAgainDeeper_IsAnError()
    {
        SqlSession session = SessionWithChain("SELECT 1 a", "SELECT (SELECT a FROM PREVIOUS) a", 500);
        session.Execute("CREATE VIEW w AS SELECT a FROM v500 WHERE (SELECT a FROM v500)");

        Assert.AreEqual(TooLarge, Session.SessionQueries.ErrorOf(session, "SELECT * FROM w"));
    }

    /// <summary>
    /// Each view reads the last twice, so the reads double with each. Only that it ends in SQLite's error is checked, not how
    /// soon. Fifteen would answer in the shell too, but in more time than was waited for.
    /// </summary>
    [TestMethod]
    [DataRow("SELECT a FROM t", "SELECT x.a FROM PREVIOUS x, PREVIOUS y", 16, "v0")]
    [DataRow("SELECT a FROM t", "SELECT x.a FROM PREVIOUS x, PREVIOUS y", 400, "v0")]
    [DataRow("SELECT a FROM t", "SELECT a FROM PREVIOUS WHERE EXISTS (SELECT 1 FROM PREVIOUS)", 16, "v0")]
    [DataRow("SELECT a FROM t WHERE EXISTS (SELECT 1 FROM t)", "SELECT a FROM PREVIOUS WHERE EXISTS (SELECT 1 FROM PREVIOUS)", 15, "t")]
    public void Select_ViewsThatMultiply_IsAnError(string first, string next, int length, string named)
    {
        SqlSession session = SessionWithChain(first, next, length);

        Assert.AreEqual($"too many references to \"{named}\": max 65535", Session.SessionQueries.ErrorOf(session, $"SELECT * FROM v{length}"));
        Assert.AreEqual("1", RowsOf(session, "SELECT * FROM v5"));
    }

    private static SqlSession SessionWithChain(string first, string next, int length)
    {
        SqlSession session = NewSession("CREATE TABLE t(a)", "INSERT INTO t VALUES(1)", "COMMIT", "CREATE VIEW v0 AS " + first);

        // On one deep stack, as a thread for each statement takes most of the time.
        return SqlDeepStack.Run(() =>
        {
            for (int number = 1; number <= length; number++)
            {
                session.Execute($"CREATE VIEW v{number} AS {next.Replace("PREVIOUS", $"v{number - 1}", StringComparison.Ordinal)}");
            }

            return session;
        });
    }
}
