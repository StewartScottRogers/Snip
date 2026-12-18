using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;
using Snip.Csvkit.Sql.UnitTests.Parsing.Expressions;
using static Snip.Csvkit.Sql.UnitTests.Evaluation.EvaluatedExpressions;

namespace Snip.Csvkit.Sql.UnitTests.Evaluation;

/// <summary>
/// The evaluator's entry points and the nodes it answers itself: parameters (sqlite.org <c>lang_expr.html</c> section 4),
/// EXISTS (section 10) and scalar subqueries (section 11), SQLite 3.50.4 documentation. Rows marked observed come from
/// the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlExpressionEvaluatorTests
{
    [TestMethod]
    public void Evaluate_BoundParameter_IsItsValue()
    {
        FakeEvaluationScope scope = new();
        scope.Parameters[":name"] = SqlValue.FromText("bound");

        string bound = Describe(":name", scope);
        string unbound = Describe("?1", scope);

        Assert.AreEqual("text:bound", bound);
        Assert.AreEqual("null", unbound, "4: a parameter with no value bound is NULL.");
    }

    [TestMethod]
    [DataRow("EXISTS (SELECT some)", "integer:1", DisplayName = "10: 1 when the subquery returns a row")]
    [DataRow("EXISTS (SELECT none)", "integer:0", DisplayName = "10: 0 when it returns none")]
    [DataRow("NOT EXISTS (SELECT none)", "integer:1")]
    [DataRow("EXISTS (SELECT nulls)", "integer:1", DisplayName = "10: a row of NULLs is still a row")]
    public void Evaluate_Exists_IsWhetherARowCame(string sql, string expected)
    {
        FakeEvaluationScope scope = new FakeEvaluationScope()
            .WithSubquery("some", SqlAffinity.None, null, SqlValue.FromInteger(1))
            .WithSubquery("none", SqlAffinity.None, null)
            .WithSubquery("nulls", SqlAffinity.None, null, SqlValue.Null);

        string value = Describe(sql, scope);

        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    [DataRow("(SELECT b)", "integer:5", DisplayName = "11: the first row's value")]
    [DataRow("(SELECT none)", "null", DisplayName = "11: NULL when no row comes")]
    [DataRow("(SELECT b) = '5'", "integer:1", DisplayName = "Observed: a scalar subquery carries its column's affinity")]
    [DataRow("'5' = (SELECT b)", "integer:1")]
    [DataRow("(SELECT a) = 'X'", "integer:0", DisplayName = "Observed: but not its column's collation")]
    [DataRow("CASE 'X' WHEN (SELECT a) THEN 1 ELSE 0 END", "integer:0")]
    public void Evaluate_ScalarSubquery_IsItsFirstValue(string sql, string expected)
    {
        FakeEvaluationScope scope = new FakeEvaluationScope()
            .WithSubquery("b", SqlAffinity.Integer, null, SqlValue.FromInteger(5), SqlValue.FromInteger(6))
            .WithSubquery("a", SqlAffinity.Text, SqlCollations.NoCase, SqlValue.FromText("x"))
            .WithSubquery("none", SqlAffinity.None, null);

        string value = Describe(sql, scope);

        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    public void Evaluate_ScalarSubqueryOfTwoColumns_IsSubSelectReturnsColumns()
    {
        FakeEvaluationScope scope = new();
        scope.Subqueries["pair"] = TwoColumns([SqlValue.FromInteger(1), SqlValue.FromInteger(2)]);

        string message = ErrorOf("(SELECT pair) + 1", scope);

        Assert.AreEqual("sub-select returns 2 columns - expected 1", message, "Observed, sqlite3 3.50.4.");
    }

    [TestMethod]
    [DataRow("(1,2) = (SELECT pair)", "integer:1", DisplayName = "11: a subquery of two columns is a row value in a comparison")]
    [DataRow("(1,3) > (SELECT pair)", "integer:1")]
    [DataRow("(1,2) = (SELECT nopair)", "null", DisplayName = "11: no row compares as NULLs")]
    public void Evaluate_RowSubqueryInComparison_ComparesItsFirstRow(string sql, string expected)
    {
        FakeEvaluationScope scope = new();
        scope.Subqueries["pair"] = TwoColumns([SqlValue.FromInteger(1), SqlValue.FromInteger(2)]);
        scope.Subqueries["nopair"] = TwoColumns();

        string value = Describe(sql, scope);

        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    [DataRow("1 = 1", true)]
    [DataRow("1 = 2", false)]
    [DataRow("NULL", null)]
    public void IsTrue_Condition_ReadsItAsABoolean(string sql, bool? expected)
    {
        SqlExpressionEvaluator evaluator = new(new SqlFunctionRegistry());

        bool? truth = evaluator.IsTrue(ExpressionTrees.Parse(sql), new FakeEvaluationScope());

        Assert.AreEqual(expected, truth);
    }

    [TestMethod]
    public void Evaluate_NodeTypeItDoesNotKnow_Throws()
    {
        SqlExpressionEvaluator evaluator = new(new SqlFunctionRegistry());

        ArgumentException error = Assert.ThrowsExactly<ArgumentException>(() => evaluator.Evaluate(new UnknownExpression(), new FakeEvaluationScope()));

        StringAssert.Contains(error.Message, nameof(UnknownExpression));
    }

    [TestMethod]
    public void PublicMembers_NullArguments_Throw()
    {
        SqlExpressionEvaluator evaluator = new(new SqlFunctionRegistry());
        SqlExpression one = new SqlLiteralExpression(SqlLiteralKind.Integer, "1");

        Assert.ThrowsExactly<ArgumentNullException>(() => new SqlExpressionEvaluator(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => evaluator.Evaluate(null!, new FakeEvaluationScope()));
        Assert.ThrowsExactly<ArgumentNullException>(() => evaluator.Evaluate(one, null!));
    }

    private static Snip.Csvkit.Sql.Evaluation.SqlSubqueryResult TwoColumns(params IReadOnlyList<SqlValue>[] rows) =>
        new([new SqlSubqueryColumn(SqlAffinity.None, null), new SqlSubqueryColumn(SqlAffinity.None, null)], rows);

    private sealed record UnknownExpression : SqlExpression;
}
