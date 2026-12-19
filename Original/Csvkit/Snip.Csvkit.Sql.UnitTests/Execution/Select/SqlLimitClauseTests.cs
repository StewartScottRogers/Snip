using static Snip.Csvkit.Sql.UnitTests.Execution.Select.SelectQueries;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Select;

/// <summary>
/// LIMIT and OFFSET: sqlite.org <c>lang_select.html</c> section 4 (a negative LIMIT is no limit, <c>LIMIT a, b</c> is
/// OFFSET a), SQLite 3.50.4 documentation; which values are a <c>datatype mismatch</c> was observed from the sqlite3
/// 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlLimitClauseTests
{
    [TestMethod]
    [DataRow("SELECT a FROM t LIMIT 2", "'a'\n1\n2")]
    [DataRow("SELECT a FROM t LIMIT 0", "'a'")]
    [DataRow("SELECT a FROM t LIMIT -1", "'a'\n1\n2\nNULL", DisplayName = "4: negative is no limit")]
    [DataRow("SELECT a FROM t LIMIT 1 OFFSET 1", "'a'\n2")]
    [DataRow("SELECT a FROM t LIMIT 2 OFFSET -1", "'a'\n1\n2", DisplayName = "A negative OFFSET is zero")]
    [DataRow("SELECT a FROM t LIMIT 1, 2", "'a'\n2\nNULL", DisplayName = "4: LIMIT offset, count")]
    [DataRow("SELECT a FROM t LIMIT 9223372036854775807 OFFSET 2", "'a'\nNULL")]
    [DataRow("SELECT a FROM t ORDER BY a DESC LIMIT 1 OFFSET 1", "'a'\n1", DisplayName = "After ORDER BY")]
    [DataRow("SELECT a FROM t LIMIT 2.0", "'a'\n1\n2", DisplayName = "A whole REAL (observed)")]
    [DataRow("SELECT a FROM t LIMIT 1e0", "'a'\n1")]
    [DataRow("SELECT a FROM t LIMIT '2'", "'a'\n1\n2", DisplayName = "Numeric text (observed)")]
    [DataRow("SELECT a FROM t LIMIT ' 2 '", "'a'\n1\n2")]
    [DataRow("SELECT a FROM t LIMIT '1.0'", "'a'\n1")]
    [DataRow("SELECT a FROM t LIMIT 1+1", "'a'\n1\n2")]
    [DataRow("SELECT a FROM t LIMIT (SELECT 1)", "'a'\n1")]
    public void Apply_Values_KeepTheRowsAsked(string sql, string expected)
    {
        string result = Show(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("SELECT a FROM t LIMIT 'a'")]
    [DataRow("SELECT a FROM t LIMIT 1.5")]
    [DataRow("SELECT a FROM t LIMIT NULL")]
    [DataRow("SELECT a FROM t LIMIT x'01'")]
    [DataRow("SELECT a FROM t LIMIT 1 OFFSET 'x'")]
    [DataRow("SELECT a FROM t LIMIT 1 OFFSET NULL")]
    [DataRow("SELECT a FROM e LIMIT 'a'", DisplayName = "Before any row is read")]
    public void Evaluate_NotAnInteger_IsDatatypeMismatch(string sql)
    {
        string message = ErrorOf(sql);

        Assert.AreEqual("datatype mismatch", message, "Observed, sqlite3 3.50.4.");
    }

    [TestMethod]
    [DataRow("SELECT a FROM t LIMIT a", "no such column: a", DisplayName = "LIMIT sees no FROM column")]
    [DataRow("SELECT x FROM t LIMIT w", "no such column: w", DisplayName = "Before the result columns")]
    [DataRow("SELECT x FROM t LIMIT 1 OFFSET z", "no such column: z")]
    [DataRow("SELECT a FROM v LIMIT w OFFSET z", "no such column: w", DisplayName = "LIMIT before OFFSET")]
    [DataRow("SELECT a FROM t LIMIT count(*)", "misuse of aggregate function count()")]
    public void Evaluate_BadName_IsSqliteError(string sql, string expected)
    {
        string message = ErrorOf(sql);

        Assert.AreEqual(expected, message, "Observed, sqlite3 3.50.4.");
    }
}
