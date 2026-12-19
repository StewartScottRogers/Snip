using Snip.Csvkit.Sql.Ast.Statements;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Expressions.ExpressionTrees;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Select.SelectTrees;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Select;

/// <summary>
/// The WITH clause, from sqlite.org <c>lang_with.html</c> section 1 ("common-table-expression":
/// <c>name [(columns)] AS [[NOT] MATERIALIZED] (select)</c>) and section 4 (materialization hints), SQLite 3.50.4.
/// RECURSIVE is outside the subset (ADR-0153). Rows marked observed were measured with the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlWithClauseParserTests
{
    [TestMethod]
    public void Parse_TwoTables_KeepsNamesColumnsHintsAndSelects()
    {
        SqlSelectStatement tree = ParseSelect("WITH x(a, \"b\") AS MATERIALIZED (SELECT 1, 2), 'y' AS NOT MATERIALIZED (VALUES (3)), z AS (SELECT 4) SELECT 5");

        SqlCommonTableExpression[] tables =
        [
            new("x", ["a", "b"], SqlMaterialization.Materialized, Statement(Core(Column(Integer("1"), "1"), Column(Integer("2"), "2")))),
            new("y", [], SqlMaterialization.NotMaterialized, Statement(new SqlValuesBody([[Integer("3")]]))),
            new("z", [], SqlMaterialization.Default, Statement(SelectInteger("4"))),
        ];
        Assert.AreEqual(new SqlSelectStatement([.. tables], SelectInteger("5"), [], null, null), tree);
    }

    [TestMethod]
    public void Parse_TableSelectWithOrderByAndLimit_KeepsThemInTheTable()
    {
        SqlSelectStatement tree = ParseSelect("WITH x AS (SELECT 1 LIMIT 1) VALUES (2)");

        SqlSelectStatement inner = new([], SelectInteger("1"), [], Integer("1"), null);
        SqlSelectStatement expected = new([new("x", [], SqlMaterialization.Default, inner)], new SqlValuesBody([[Integer("2")]]), [], null, null);
        Assert.AreEqual(expected, tree);
    }

    [TestMethod]
    [DataRow("WITH x AS (SELECT 1), x AS (SELECT 2) SELECT 1", "duplicate WITH table name: x", DisplayName = "Same name (observed)")]
    [DataRow("WITH x AS (SELECT 1), X AS (SELECT 2) SELECT 1", "duplicate WITH table name: X", DisplayName = "Case ignored, second name given (observed)")]
    [DataRow("WITH \"x\" AS (SELECT 1), x AS (SELECT 2) SELECT 1", "duplicate WITH table name: x", DisplayName = "Quoted and bare (observed)")]
    [DataRow("WITH x AS (SELECT 1), x AS (SELECT 2) SELECT 1 WHERE", "duplicate WITH table name: x", DisplayName = "Before a later syntax error (observed)")]
    [DataRow("WITH x AS (SELECT 1), x AS (SELECT 2 WHERE) SELECT 1", "near \")\": syntax error", DisplayName = "After the table's own syntax error (observed)")]
    public void Parse_DuplicateTableName_IsSqlitesError(string sql, string message)
    {
        string error = SelectErrorOf(sql);

        Assert.AreEqual(message, error);
    }

    [TestMethod]
    [DataRow("WITH RECURSIVE c(x) AS (SELECT 1) SELECT * FROM c", "near \"RECURSIVE\": syntax error", DisplayName = "Refused at RECURSIVE")]
    [DataRow("with recursive c AS (SELECT 1) SELECT 1", "near \"recursive\": syntax error", DisplayName = "As written")]
    [DataRow("WITH RECURSIVE 'c' AS (SELECT 1) SELECT 1", "near \"RECURSIVE\": syntax error", DisplayName = "Before a string name")]
    [DataRow("WITH RECURSIVE AS (SELECT 1) SELECT 1", "near \"AS\": syntax error", DisplayName = "RECURSIVE is never a name after WITH (observed)")]
    [DataRow("WITH RECURSIVE(x) AS (SELECT 1) SELECT 1", "near \"(\": syntax error", DisplayName = "Nor before columns (observed)")]
    [DataRow("WITH RECURSIVE", "incomplete input", DisplayName = "Nothing after it (observed)")]
    public void Parse_Recursive_IsRefused(string sql, string message)
    {
        string error = SelectErrorOf(sql);

        Assert.AreEqual(message, error);
    }

    [TestMethod]
    [DataRow("WITH x", "incomplete input", DisplayName = "Name alone (observed)")]
    [DataRow("WITH x AS SELECT 1", "near \"SELECT\": syntax error", DisplayName = "Unparenthesized SELECT (observed)")]
    [DataRow("WITH x AS MATERIALIZED SELECT 1", "near \"SELECT\": syntax error", DisplayName = "Hint, then no parenthesis (observed)")]
    [DataRow("WITH x AS NOT (SELECT 1) SELECT 1", "near \"(\": syntax error", DisplayName = "NOT without MATERIALIZED (observed)")]
    [DataRow("WITH x(a,) AS (SELECT 1) SELECT 1", "near \")\": syntax error", DisplayName = "Trailing comma in columns (observed)")]
    [DataRow("WITH x() AS (SELECT 1) SELECT 1", "near \")\": syntax error", DisplayName = "Empty columns (observed)")]
    [DataRow("WITH x AS (SELECT 1) WITH y AS (SELECT 2) SELECT 1", "near \"WITH\": syntax error", DisplayName = "Two WITH clauses (observed)")]
    [DataRow("WITH x AS (SELECT 1 SELECT 2", "near \"SELECT\": syntax error", DisplayName = "Unclosed table (observed)")]
    public void Parse_MalformedWith_IsSqlitesSyntaxError(string sql, string message)
    {
        string error = SelectErrorOf(sql);

        Assert.AreEqual(message, error);
    }
}
