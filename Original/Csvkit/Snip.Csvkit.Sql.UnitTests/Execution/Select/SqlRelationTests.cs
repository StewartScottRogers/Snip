using static Snip.Csvkit.Sql.UnitTests.Execution.Select.SelectQueries;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Select;

/// <summary>
/// Name resolution against a FROM clause: sqlite.org <c>lang_select.html</c> section 2.2 and <c>lang_expr.html</c>
/// (column names), SQLite 3.50.4 documentation; the ambiguity messages were observed from the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlRelationTests
{
    [TestMethod]
    [DataRow("SELECT b FROM t, u", "ambiguous column name: b")]
    [DataRow("SELECT a FROM (SELECT 1 a), (SELECT 2 a)", "ambiguous column name: a")]
    [DataRow("SELECT x.b FROM t x, u x", "ambiguous column name: x.b")]
    [DataRow("SELECT x.b FROM t x, t x", "ambiguous column name: x.b")]
    [DataRow("SELECT main.t.b FROM t, main.t", "ambiguous column name: main.t.b")]
    [DataRow("SELECT a AS b FROM t, u WHERE b = 'x'", "ambiguous column name: b", DisplayName = "Before an alias")]
    public void Find_TwoColumnsAnswer_IsAmbiguous(string sql, string expected)
    {
        string message = ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }

    [TestMethod]
    [DataRow("SELECT T1.a FROM t AS T1 WHERE t1.a = 1", "'a'\n1", DisplayName = "An alias ignores case")]
    [DataRow("SELECT main.t.a FROM t LIMIT 1", "'a'\n1", DisplayName = "A schema reaches an unaliased table")]
    [DataRow("SELECT MAIN.T.A FROM t LIMIT 1", "'a'\n1")]
    [DataRow("SELECT main.x.a FROM t AS x LIMIT 1", "'a'\n1", DisplayName = "A schema reaches a table by its alias (observed)")]
    [DataRow("SELECT x.a FROM t x, u x LIMIT 1", "'a'\n1", DisplayName = "One of two same-named sources has the column")]
    [DataRow("SELECT b FROM t JOIN u USING (b) LIMIT 1", "'b'\n'x'", DisplayName = "A merged column is one")]
    [DataRow("SELECT x.a FROM t AS x LIMIT 1", "'a'\n1")]
    [DataRow("SELECT x.a FROM (t) AS x LIMIT 1", "'a'\n1")]
    public void Find_OneColumnAnswers_ReadsIt(string sql, string expected)
    {
        string result = Show(sql);

        Assert.AreEqual(expected, result);
    }
}
