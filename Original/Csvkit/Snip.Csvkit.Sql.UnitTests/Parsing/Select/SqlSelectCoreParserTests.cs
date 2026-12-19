using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Expressions.ExpressionTrees;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Select.SelectTrees;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Select;

/// <summary>
/// The select core, from sqlite.org <c>lang_select.html</c> section 2 ("select-core"): <c>SELECT [DISTINCT|ALL]</c>,
/// result columns, FROM, WHERE, GROUP BY and HAVING in that order (SQLite 3.50.4). Rows marked observed were measured
/// with the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlSelectCoreParserTests
{
    [TestMethod]
    public void Parse_EveryClause_FillsTheCore()
    {
        SqlSelectStatement tree = ParseSelect("SELECT a FROM t WHERE a > 1 GROUP BY a, b HAVING count(*) > 2");

        SqlSelectCore expected = new(
            false,
            [Column(Column("a"), "a")],
            Table("t"),
            Binary(SqlBinaryOperator.Greater, Column("a"), Integer("1")),
            [Column("a"), Column("b")],
            Binary(SqlBinaryOperator.Greater, new SqlFunctionCallExpression("count", false, true, [], [], null), Integer("2")));
        Assert.AreEqual(Statement(expected), tree);
    }

    [TestMethod]
    public void Parse_Distinct_IsDistinct()
    {
        SqlSelectStatement tree = ParseSelect("SELECT DISTINCT 1");

        Assert.AreEqual(Statement(SelectInteger("1") with { IsDistinct = true }), tree);
    }

    [TestMethod]
    public void Parse_All_IsNotDistinct()
    {
        SqlSelectStatement tree = ParseSelect("SELECT ALL 1");

        Assert.AreEqual(Statement(SelectInteger("1")), tree);
    }

    [TestMethod]
    public void Parse_HavingWithoutGroupBy_Parses()
    {
        SqlSelectStatement tree = ParseSelect("SELECT 1 HAVING 1");

        Assert.AreEqual(Statement(SelectInteger("1") with { Having = Integer("1") }), tree, "observed: the error comes later, from resolution");
    }

    [TestMethod]
    [DataRow("SELECT DISTINCT ALL 1", "near \"ALL\": syntax error", DisplayName = "DISTINCT ALL (observed)")]
    [DataRow("SELECT", "incomplete input", DisplayName = "No columns (observed)")]
    [DataRow("SELECT FROM t", "near \"FROM\": syntax error", DisplayName = "FROM for a column (observed)")]
    [DataRow("SELECT a, FROM t", "near \"FROM\": syntax error", DisplayName = "Trailing comma (observed)")]
    [DataRow("SELECT 1 FROM", "incomplete input", DisplayName = "FROM without a source (observed)")]
    [DataRow("SELECT 1 WHERE", "incomplete input", DisplayName = "WHERE without a condition (observed)")]
    [DataRow("SELECT 1 GROUP BY", "incomplete input", DisplayName = "GROUP BY without terms (observed)")]
    [DataRow("SELECT 1 GROUP a", "near \"a\": syntax error", DisplayName = "GROUP without BY (observed)")]
    [DataRow("SELECT a FROM t GROUP BY a HAVING", "incomplete input", DisplayName = "HAVING without a condition (observed)")]
    [DataRow("SELECT a FROM t HAVING count(*) > 0 GROUP BY a", "near \"GROUP\": syntax error", DisplayName = "HAVING before GROUP BY (observed)")]
    public void Parse_MalformedCore_IsSqlitesSyntaxError(string sql, string message)
    {
        string error = SelectErrorOf(sql);

        Assert.AreEqual(message, error);
    }
}
