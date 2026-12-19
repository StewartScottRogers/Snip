using Snip.Csvkit.Sql.Ast.Statements;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Expressions.ExpressionTrees;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Select.SelectTrees;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Select;

/// <summary>
/// Aliases of result columns and FROM sources, from sqlite.org <c>syntax/result-column.html</c> and
/// <c>syntax/table-or-subquery.html</c> (<c>[AS] alias</c>), SQLite 3.50.4. Which keywords may stand as an alias
/// without AS was observed with the sqlite3 3.50.4 shell for each of the 89 name keywords, in both places.
/// </summary>
[TestClass]
public sealed class SqlAliasParserTests
{
    [TestMethod]
    [DataRow("SELECT 1 AS x", "x", DisplayName = "AS name")]
    [DataRow("SELECT 1 x", "x", DisplayName = "Name alone")]
    [DataRow("SELECT 1 'x'", "x", DisplayName = "String alone (observed)")]
    [DataRow("SELECT 1 AS 'x'", "x", DisplayName = "AS string (observed)")]
    [DataRow("SELECT 1 [x]", "x", DisplayName = "Bracketed (observed)")]
    [DataRow("SELECT 1 key", "key", DisplayName = "Name keyword as written (observed)")]
    [DataRow("SELECT 1 AS left", "left", DisplayName = "Join keyword after AS (observed)")]
    [DataRow("SELECT 1 AS INDEXED", "INDEXED", DisplayName = "INDEXED after AS (observed)")]
    [DataRow("SELECT 1 with", "with", DisplayName = "WITH (observed)")]
    [DataRow("SELECT count(*) filter", "filter", DisplayName = "FILTER not before a parenthesis (observed)")]
    public void TryParse_ResultColumnAlias_IsTheName(string sql, string alias)
    {
        SqlResultColumn column = ColumnsOf(sql)[0];

        Assert.AreEqual(alias, ((SqlExpressionResultColumn)column).Alias);
    }

    [TestMethod]
    [DataRow("t x", "x", DisplayName = "Name alone")]
    [DataRow("t AS left", "left", DisplayName = "Join keyword after AS (observed)")]
    [DataRow("t window", "window", DisplayName = "WINDOW not before a name and AS (observed)")]
    [DataRow("t over", "over", DisplayName = "OVER not after a parenthesis (observed)")]
    [DataRow("t recursive", "recursive", DisplayName = "RECURSIVE (observed)")]
    [DataRow("t like", "like", DisplayName = "LIKE, which a result column would take as an operator (observed)")]
    public void TryParse_TableAlias_IsTheName(string from, string alias)
    {
        SqlTableSource? source = FromOf("SELECT 1 FROM " + from);

        Assert.AreEqual(Table("t", alias), source);
    }

    [TestMethod]
    [DataRow("SELECT 1 CROSS", "near \"CROSS\": syntax error", DisplayName = "CROSS (observed)")]
    [DataRow("SELECT 1 FULL", "near \"FULL\": syntax error", DisplayName = "FULL (observed)")]
    [DataRow("SELECT 1 INNER", "near \"INNER\": syntax error", DisplayName = "INNER (observed)")]
    [DataRow("SELECT 1 LEFT", "near \"LEFT\": syntax error", DisplayName = "LEFT (observed)")]
    [DataRow("SELECT 1 NATURAL", "near \"NATURAL\": syntax error", DisplayName = "NATURAL (observed)")]
    [DataRow("SELECT 1 OUTER", "near \"OUTER\": syntax error", DisplayName = "OUTER (observed)")]
    [DataRow("SELECT 1 RIGHT", "near \"RIGHT\": syntax error", DisplayName = "RIGHT (observed)")]
    [DataRow("SELECT 1 INDEXED", "near \"INDEXED\": syntax error", DisplayName = "INDEXED (observed)")]
    [DataRow("SELECT 1 FROM t NATURAL", "incomplete input", DisplayName = "A join keyword after a table starts a join (observed)")]
    [DataRow("SELECT 1 x y", "near \"y\": syntax error", DisplayName = "Two aliases (observed)")]
    [DataRow("SELECT 1 FROM t x y", "near \"y\": syntax error", DisplayName = "Two table aliases (observed)")]
    [DataRow("SELECT 1 AS", "incomplete input", DisplayName = "AS alone (observed)")]
    [DataRow("SELECT 1 AS FROM t", "near \"FROM\": syntax error", DisplayName = "AS before FROM (observed)")]
    [DataRow("SELECT 1 1", "near \"1\": syntax error", DisplayName = "A number (observed)")]
    public void TryParse_NotAnAlias_IsSqlitesSyntaxError(string sql, string message)
    {
        string error = SelectErrorOf(sql);

        Assert.AreEqual(message, error);
    }

    [TestMethod]
    public void TryParse_NoAlias_IsNull()
    {
        SqlResultColumn column = ColumnsOf("SELECT a FROM t")[0];

        Assert.AreEqual(Column(Column("a"), "a"), column);
    }
}
