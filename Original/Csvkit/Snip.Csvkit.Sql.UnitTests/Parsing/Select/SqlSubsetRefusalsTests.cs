using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Select.SelectTrees;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Select;

/// <summary>
/// Window functions and the WINDOW clause (sqlite.org <c>windowfunctions.html</c>) are outside the subset (ADR-0153) and
/// are refused with SQLite's syntax error at their keyword, as the library's CLAUDE.md records. When OVER and WINDOW are
/// keywords at all, and SQLite's own error for the malformed rows, was observed with the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlSubsetRefusalsTests
{
    [TestMethod]
    [DataRow("SELECT count(*) OVER () FROM t", "near \"OVER\": syntax error", DisplayName = "OVER ()")]
    [DataRow("SELECT count(*) over w FROM t", "near \"over\": syntax error", DisplayName = "OVER name, as written")]
    [DataRow("SELECT count(*) OVER over", "near \"OVER\": syntax error", DisplayName = "A window named over")]
    [DataRow("SELECT count(*) FILTER (WHERE 1) OVER ()", "near \"OVER\": syntax error", DisplayName = "After FILTER")]
    [DataRow("SELECT 1 + max(a) OVER (PARTITION BY b) FROM t", "near \"OVER\": syntax error", DisplayName = "Inside a larger expression")]
    [DataRow("SELECT (a) OVER w FROM t", "near \"OVER\": syntax error", DisplayName = "After any parenthesis (observed: SQLite's own error)")]
    [DataRow("SELECT * FROM t ORDER BY count(*) OVER ()", "near \"OVER\": syntax error", DisplayName = "In ORDER BY")]
    [DataRow("SELECT * FROM t WHERE f() OVER () > 1", "near \"OVER\": syntax error", DisplayName = "In WHERE")]
    [DataRow("SELECT f(g() OVER ())", "near \"OVER\": syntax error", DisplayName = "In an argument")]
    [DataRow("SELECT * FROM json_each('[1]') OVER (x)", "near \"OVER\": syntax error", DisplayName = "After a table function (observed: SQLite's own error)")]
    [DataRow("SELECT * FROM t WINDOW w AS ()", "near \"WINDOW\": syntax error", DisplayName = "WINDOW clause after FROM")]
    [DataRow("SELECT a FROM t GROUP BY a HAVING 1 window w AS (PARTITION BY a)", "near \"window\": syntax error", DisplayName = "WINDOW clause after HAVING, as written")]
    [DataRow("SELECT 1 WINDOW w AS ()", "near \"WINDOW\": syntax error", DisplayName = "WINDOW clause without FROM")]
    public void Parse_WindowSyntax_IsRefusedAtItsKeyword(string sql, string message)
    {
        string error = SelectErrorOf(sql);

        Assert.AreEqual(message, error);
    }

    [TestMethod]
    [DataRow("SELECT a over w FROM t", "near \"w\": syntax error", DisplayName = "OVER after a name is an alias (observed)")]
    [DataRow("SELECT a over (PARTITION BY a) FROM t", "near \"(\": syntax error", DisplayName = "Even before a parenthesis (observed)")]
    [DataRow("SELECT 1 over over", "near \"over\": syntax error", DisplayName = "A second OVER (observed)")]
    [DataRow("SELECT * FROM t WINDOW w", "near \"w\": syntax error", DisplayName = "WINDOW without AS is an alias (observed)")]
    [DataRow("SELECT * FROM t WINDOW x", "near \"x\": syntax error", DisplayName = "WINDOW name alone (observed)")]
    public void Parse_OverOrWindowAsAName_IsSqlitesSyntaxErrorAfterIt(string sql, string message)
    {
        string error = SelectErrorOf(sql);

        Assert.AreEqual(message, error);
    }

    [TestMethod]
    [DataRow("SELECT count(*) over", DisplayName = "Before the end (observed)")]
    [DataRow("SELECT count(*) over FROM t", DisplayName = "Before FROM (observed)")]
    [DataRow("SELECT 1 over", DisplayName = "After a literal (observed)")]
    public void Parse_OverNotBeforeAWindow_IsAnAlias(string sql)
    {
        SqlList<SqlResultColumn> columns = ColumnsOf(sql);

        Assert.AreEqual("over", ((SqlExpressionResultColumn)columns[0]).Alias);
    }
}
