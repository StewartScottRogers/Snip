using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Parsing.Expressions;
using Snip.Csvkit.Sql.Parsing.Select;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Expressions.ExpressionTrees;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Select.SelectTrees;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Select;

/// <summary>
/// Compound SELECTs, ORDER BY and LIMIT, from sqlite.org <c>lang_select.html</c> sections 1 ("compound-operator"), 3
/// (compound select: operators of equal precedence, left-associative), 4 (ORDER BY) and 5 (LIMIT and OFFSET: "LIMIT a, b"
/// is offset a, limit b), SQLite 3.50.4. Rows marked observed were measured with the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlSelectParserTests
{
    [TestMethod]
    [DataRow("SELECT 1 UNION SELECT 2", SqlCompoundOperator.Union)]
    [DataRow("SELECT 1 UNION ALL SELECT 2", SqlCompoundOperator.UnionAll)]
    [DataRow("SELECT 1 INTERSECT SELECT 2", SqlCompoundOperator.Intersect)]
    [DataRow("SELECT 1 EXCEPT SELECT 2", SqlCompoundOperator.Except)]
    public void Parse_CompoundOperator_JoinsTheTwoCores(string sql, SqlCompoundOperator compound)
    {
        SqlSelectStatement tree = ParseSelect(sql);

        Assert.AreEqual(Statement(new SqlCompoundSelect(SelectInteger("1"), compound, SelectInteger("2"))), tree);
    }

    [TestMethod]
    public void Parse_ThreeCompoundParts_AssociateToTheLeft()
    {
        SqlSelectStatement tree = ParseSelect("SELECT 1 UNION SELECT 2 EXCEPT SELECT 3");

        SqlCompoundSelect left = new(SelectInteger("1"), SqlCompoundOperator.Union, SelectInteger("2"));
        Assert.AreEqual(Statement(new SqlCompoundSelect(left, SqlCompoundOperator.Except, SelectInteger("3"))), tree);
    }

    [TestMethod]
    public void Parse_OrderByAfterCompound_AppliesToTheWhole()
    {
        SqlSelectStatement tree = ParseSelect("SELECT 1 UNION SELECT 2 ORDER BY 1 DESC, 2");

        SqlOrderingTerm[] terms =
        [
            new(Integer("1"), SqlSortDirection.Descending, SqlNullsOrder.Default),
            new(Integer("2"), SqlSortDirection.Ascending, SqlNullsOrder.Default),
        ];
        SqlSelectStatement expected = new([], new SqlCompoundSelect(SelectInteger("1"), SqlCompoundOperator.Union, SelectInteger("2")), [.. terms], null, null);
        Assert.AreEqual(expected, tree);
    }

    [TestMethod]
    public void Parse_LimitAlone_HasNoOffset()
    {
        SqlSelectStatement tree = ParseSelect("SELECT 1 LIMIT 5");

        Assert.AreEqual(new SqlSelectStatement([], SelectInteger("1"), [], Integer("5"), null), tree);
    }

    [TestMethod]
    public void Parse_LimitOffset_TakesTheLimitFirst()
    {
        SqlSelectStatement tree = ParseSelect("SELECT 1 LIMIT 5 OFFSET 2");

        Assert.AreEqual(new SqlSelectStatement([], SelectInteger("1"), [], Integer("5"), Integer("2")), tree);
    }

    [TestMethod]
    public void Parse_LimitCommaForm_TakesTheOffsetFirst()
    {
        SqlSelectStatement tree = ParseSelect("SELECT 1 LIMIT 2, 5");

        Assert.AreEqual(new SqlSelectStatement([], SelectInteger("1"), [], Integer("5"), Integer("2")), tree);
    }

    [TestMethod]
    public void Parse_OrderByAndLimit_KeepsBoth()
    {
        SqlSelectStatement tree = ParseSelect("SELECT 1 ORDER BY 1 LIMIT 1");

        SqlOrderingTerm term = new(Integer("1"), SqlSortDirection.Ascending, SqlNullsOrder.Default);
        Assert.AreEqual(new SqlSelectStatement([], SelectInteger("1"), [term], Integer("1"), null), tree);
    }

    [TestMethod]
    public void Parse_ValuesAfterCompound_IsAPart()
    {
        SqlSelectStatement tree = ParseSelect("SELECT 1 UNION VALUES (2)");

        SqlValuesBody values = new([[Integer("2")]]);
        Assert.AreEqual(Statement(new SqlCompoundSelect(SelectInteger("1"), SqlCompoundOperator.Union, values)), tree);
    }

    [TestMethod]
    public void Parse_CompoundOfValuesThenSelect_TakesOrderByAndLimit()
    {
        SqlSelectStatement tree = ParseSelect("VALUES (1) UNION SELECT 2 LIMIT 1");

        SqlCompoundSelect body = new(new SqlValuesBody([[Integer("1")]]), SqlCompoundOperator.Union, SelectInteger("2"));
        Assert.AreEqual(new SqlSelectStatement([], body, [], Integer("1"), null), tree);
    }

    [TestMethod]
    [DataRow("SELECT 1 ORDER BY 1 UNION SELECT 2", "ORDER BY clause should come after UNION not before", DisplayName = "ORDER BY before UNION (observed)")]
    [DataRow("SELECT 1 ORDER BY 1 Union All SELECT 2", "ORDER BY clause should come after UNION ALL not before", DisplayName = "ORDER BY before UNION ALL, any case (observed)")]
    [DataRow("SELECT 1 ORDER BY 1 EXCEPT SELECT 2", "ORDER BY clause should come after EXCEPT not before", DisplayName = "ORDER BY before EXCEPT (observed)")]
    [DataRow("SELECT 1 LIMIT 1 INTERSECT SELECT 2", "LIMIT clause should come after INTERSECT not before", DisplayName = "LIMIT before INTERSECT (observed)")]
    [DataRow("SELECT 1 ORDER BY 1 LIMIT 1 UNION SELECT 2", "ORDER BY clause should come after UNION not before", DisplayName = "ORDER BY is named before LIMIT (observed)")]
    [DataRow("SELECT 1 ORDER BY 1 UNION SELECT", "incomplete input", DisplayName = "Raised only once the next part is read (observed)")]
    public void Parse_OrderByOrLimitBeforeACompoundOperator_IsSqlitesError(string sql, string message)
    {
        string error = SelectErrorOf(sql);

        Assert.AreEqual(message, error);
    }

    [TestMethod]
    [DataRow("VALUES (1) LIMIT 1", "near \"LIMIT\": syntax error", DisplayName = "VALUES takes no LIMIT (observed)")]
    [DataRow("VALUES (1) ORDER BY 1", "near \"ORDER\": syntax error", DisplayName = "VALUES takes no ORDER BY (observed)")]
    [DataRow("SELECT 1 UNION VALUES (2) ORDER BY 1", "near \"ORDER\": syntax error", DisplayName = "Nor a compound ending in VALUES (observed)")]
    [DataRow("SELECT 1 UNION", "incomplete input", DisplayName = "Operator with nothing after it (observed)")]
    [DataRow("SELECT 1 UNION DISTINCT SELECT 2", "near \"DISTINCT\": syntax error", DisplayName = "UNION DISTINCT (observed)")]
    [DataRow("SELECT 1 UNION (SELECT 2)", "near \"(\": syntax error", DisplayName = "Parenthesized part (observed)")]
    [DataRow("SELECT 1 LIMIT", "incomplete input", DisplayName = "LIMIT without a value (observed)")]
    [DataRow("SELECT 1 LIMIT 1,", "incomplete input", DisplayName = "LIMIT a, without b (observed)")]
    [DataRow("SELECT 1 LIMIT 1 OFFSET 2, 3", "near \",\": syntax error", DisplayName = "OFFSET then comma (observed)")]
    [DataRow("SELECT 1 LIMIT 1, 2 OFFSET 3", "near \"OFFSET\": syntax error", DisplayName = "Comma then OFFSET (observed)")]
    [DataRow("SELECT 1 ORDER BY", "incomplete input", DisplayName = "ORDER BY without a term (observed)")]
    [DataRow("SELECT 1 ORDER 1", "near \"1\": syntax error", DisplayName = "ORDER without BY (observed)")]
    [DataRow("SELECT 1 ORDER BY 1,", "incomplete input", DisplayName = "Trailing comma in ORDER BY (observed)")]
    [DataRow("SELECT 1 2", "near \"2\": syntax error", DisplayName = "Text after the SELECT (observed)")]
    [DataRow("UPDATE t SET a = 1", "near \"UPDATE\": syntax error", DisplayName = "Not a SELECT")]
    public void Parse_MalformedSelect_IsSqlitesSyntaxError(string sql, string message)
    {
        string error = SelectErrorOf(sql);

        Assert.AreEqual(message, error);
    }

    [TestMethod]
    public void Parse_FiveHundredCompoundParts_Parses()
    {
        string sql = "SELECT 1" + string.Concat(Enumerable.Repeat(" UNION ALL SELECT 1", 499));

        SqlSelectStatement tree = ParseSelect(sql);

        Assert.IsInstanceOfType<SqlCompoundSelect>(tree.Body);
    }

    [TestMethod]
    public void Parse_FiveHundredAndOneCompoundParts_IsTooManyTerms()
    {
        string sql = "SELECT 1" + string.Concat(Enumerable.Repeat(" UNION ALL SELECT 1", 500));

        string error = SelectErrorOf(sql);

        Assert.AreEqual("too many terms in compound SELECT", error, "observed: 500 parts run, 501 do not");
    }

    [TestMethod]
    public void Parse_ScalarSubquery_ParsesThroughTheSelectParser()
    {
        SqlSelectStatement tree = ParseSelect("SELECT (SELECT 1 UNION SELECT 2)");

        SqlSelectStatement inner = Statement(new SqlCompoundSelect(SelectInteger("1"), SqlCompoundOperator.Union, SelectInteger("2")));
        Assert.AreEqual(Statement(Core(Column(new SqlSubqueryExpression(inner), "(SELECT 1 UNION SELECT 2)"))), tree);
    }

    [TestMethod]
    public void ParseSelect_Subquery_LeavesTheCursorOnTheClosingParenthesis()
    {
        SqlTokenCursor cursor = new("SELECT 1 LIMIT 1) x");

        SqlSelectStatement select = new SqlSelectParser().ParseSelect(cursor);

        Assert.AreEqual(new SqlSelectStatement([], SelectInteger("1"), [], Integer("1"), null), select);
        Assert.AreEqual(")", cursor.Current.Text);
    }

    [TestMethod]
    public void ParseSelect_NullCursor_Throws()
    {
        SqlSelectParser parser = new();

        Assert.ThrowsExactly<ArgumentNullException>(() => parser.ParseSelect(null!));
    }
}
