using static Snip.Csvkit.Sql.UnitTests.Execution.Statements.StatementScripts;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>
/// What an ON CONFLICT target names: sqlite.org <c>lang_upsert.html</c>, SQLite 3.50.4 documentation. Every answer was
/// observed from the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlUpsertTargetTests
{
    private const string NoMatch = "ON CONFLICT clause does not match any PRIMARY KEY or UNIQUE constraint";

    [TestMethod]
    [DataRow("CREATE TABLE t(a UNIQUE, b)", "(1, 2)", "(a)")]
    [DataRow("CREATE TABLE t(a UNIQUE, b)", "(1, 2)", "((t.\"A\"))")]
    [DataRow("CREATE TABLE t(a UNIQUE, b)", "(1, 2)", "(a) WHERE b > 0", DisplayName = "A WHERE matters to no index but a partial one")]
    [DataRow("CREATE TABLE t(a INTEGER PRIMARY KEY, b)", "(1, 2)", "(a)")]
    [DataRow("CREATE TABLE t(a INTEGER PRIMARY KEY, b)", "(1, 2)", "(rowid)")]
    [DataRow("CREATE TABLE t(a, b, UNIQUE(a, b))", "(1, 2)", "(b, a)")]
    [DataRow("CREATE TABLE t(a UNIQUE COLLATE NOCASE, b)", "('X', 2)", "(a)")]
    [DataRow("CREATE TABLE t(a UNIQUE COLLATE NOCASE, b)", "('X', 2)", "(a COLLATE nocase)")]
    [DataRow("CREATE TABLE t(a, b); CREATE UNIQUE INDEX i ON t(a COLLATE NOCASE)", "('X', 2)", "(a)", DisplayName = "No COLLATE matches any collation")]
    [DataRow("CREATE TABLE t(a, b); CREATE UNIQUE INDEX i ON t(a DESC)", "(1, 2)", "(a ASC)")]
    [DataRow("CREATE TABLE t(a, b); CREATE UNIQUE INDEX i ON t(a) WHERE b > 0", "(1, 2)", "(a) WHERE t.b > 0")]
    [DataRow("CREATE TABLE t(a, b); CREATE INDEX n ON t(a); CREATE UNIQUE INDEX i ON t(a + b)", "(1, 2)", "(a + b)")]
    public void ConstraintOf_MatchingTarget_FindsIt(string schema, string row, string target)
    {
        string rows = Run($"{schema}; INSERT INTO t VALUES{row.Replace('X', 'x')}; INSERT INTO t VALUES{row} ON CONFLICT{target} DO UPDATE SET b = 'hit'; SELECT b FROM t");

        Assert.AreEqual("'hit'", rows);
    }

    [TestMethod]
    [DataRow("CREATE TABLE t(a UNIQUE, b)", "(b)", NoMatch)]
    [DataRow("CREATE TABLE t(a UNIQUE, b)", "(a, b)", NoMatch)]
    [DataRow("CREATE TABLE t(a UNIQUE, b)", "(+a)", NoMatch)]
    [DataRow("CREATE TABLE t(a UNIQUE, b)", "((SELECT 1))", NoMatch)]
    [DataRow("CREATE TABLE t(a UNIQUE, b)", "(a COLLATE NOCASE)", NoMatch)]
    [DataRow("CREATE TABLE t(a UNIQUE, b)", "(a COLLATE zz)", NoMatch, DisplayName = "An unknown collation is no error of its own")]
    [DataRow("CREATE TABLE t(a INTEGER PRIMARY KEY, b)", "(a COLLATE BINARY)", NoMatch)]
    [DataRow("CREATE TABLE t(a INTEGER PRIMARY KEY, b)", "(b)", NoMatch)]
    [DataRow("CREATE TABLE t(a, b, UNIQUE(a, b))", "(a)", NoMatch)]
    [DataRow("CREATE TABLE t(a, b, UNIQUE(a, b))", "(b, a, a)", NoMatch)]
    [DataRow("CREATE TABLE t(a, b)", "(rowid, a)", NoMatch)]
    [DataRow("CREATE TABLE t(a, b); CREATE UNIQUE INDEX i ON t(a) WHERE b > 0", "(a)", NoMatch)]
    [DataRow("CREATE TABLE t(a, b); CREATE UNIQUE INDEX i ON t(a) WHERE b > 0", "(a) WHERE b > 1", NoMatch)]
    [DataRow("CREATE TABLE t(a UNIQUE, b)", "(nocol)", "no such column: nocol")]
    [DataRow("CREATE TABLE t(a UNIQUE, b)", "(a) WHERE nocol > 0", "no such column: nocol")]
    [DataRow("CREATE TABLE t(a UNIQUE, b)", "(a) WHERE count(*)", "misuse of aggregate function count()")]
    public void ConstraintOf_OtherTarget_IsSqliteError(string schema, string target, string expected)
    {
        string error = ErrorOf($"{schema}; INSERT INTO t VALUES(1, 2) ON CONFLICT{target} DO NOTHING");

        Assert.AreEqual(expected, error);
    }

    [TestMethod]
    public void ConstraintOf_AliasedTable_IsNamedByItsAlias()
    {
        string transcript = Run("CREATE TABLE t(a UNIQUE); INSERT INTO t AS x VALUES(1) ON CONFLICT(x.a) DO NOTHING; INSERT INTO t AS x VALUES(2) ON CONFLICT(t.a) DO NOTHING; SELECT * FROM t");

        Assert.AreEqual("error: no such column: t.a\n1", transcript);
    }
}
