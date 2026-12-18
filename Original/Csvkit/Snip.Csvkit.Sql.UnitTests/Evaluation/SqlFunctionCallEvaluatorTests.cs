using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;
using Snip.Csvkit.Sql.UnitTests.Functions.Registry;
using static Snip.Csvkit.Sql.UnitTests.Evaluation.EvaluatedExpressions;

namespace Snip.Csvkit.Sql.UnitTests.Evaluation;

/// <summary>
/// Function calls: sqlite.org <c>lang_expr.html</c> section 15, SQLite 3.50.4 documentation. Every message is observed
/// from the sqlite3 3.50.4 shell. The fake functions return their argument count.
/// </summary>
[TestClass]
public sealed class SqlFunctionCallEvaluatorTests
{
    private static SqlFunctionRegistry Functions()
    {
        SqlFunctionRegistry functions = new();
        functions.Add(new FakeScalarFunction("abs", 1));
        functions.Add(new FakeScalarFunction("coalesce", SqlFunctionRegistry.AnyArgumentCount));
        functions.Add(new FakeAggregateFunction("count", 0));
        functions.Add(new FakeAggregateFunction("max", 1));
        functions.Add(new FakeScalarFunction("max", SqlFunctionRegistry.AnyArgumentCount));
        return functions;
    }

    [TestMethod]
    [DataRow("abs(1)", "integer:1")]
    [DataRow("ABS(-1)", "integer:1", DisplayName = "Names ignore ASCII case")]
    [DataRow("coalesce(1, 2, 3)", "integer:3")]
    [DataRow("abs(DISTINCT 1)", "integer:1", DisplayName = "Observed: DISTINCT is allowed on a scalar call")]
    [DataRow("max(1, 2)", "integer:2", DisplayName = "15: max() of two arguments is the scalar")]
    public void Evaluate_ScalarCall_InvokesTheFunction(string sql, string expected)
    {
        string value = Describe(sql, functions: Functions());

        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    [DataRow(1, 1)]
    [DataRow(SqlFunctionRegistry.AnyArgumentCount, SqlFunctionRegistry.AnyArgumentCount)]
    [DataRow(1, SqlFunctionRegistry.AnyArgumentCount)]
    public void Evaluate_ScalarAndAggregateEquallyExact_CallsTheScalar(int scalarCount, int aggregateCount)
    {
        SqlFunctionRegistry functions = new();
        functions.Add(new FakeScalarFunction("both", scalarCount));
        functions.Add(new FakeAggregateFunction("both", aggregateCount));

        string value = Describe("both(7)", functions: functions);

        Assert.AreEqual("integer:1", value, "The scalar answers unless only the aggregate takes exactly one argument.");
    }

    [TestMethod]
    public void Evaluate_ScalarCall_PassesTheEvaluatedArguments()
    {
        string value = Describe("lower('A' || 'B')", functions: CallableFunctions.LowerOnly());

        Assert.AreEqual("text:ab", value);
    }

    [TestMethod]
    [DataRow("count(*)", "count")]
    [DataRow("max(x)", "max")]
    public void Evaluate_AggregateCall_AsksTheScope(string sql, string name)
    {
        FakeEvaluationScope scope = new();
        scope.Aggregates[name] = SqlValue.FromInteger(42);

        string value = Describe(sql, scope, Functions());

        Assert.AreEqual("integer:42", value, "15: max() of one argument is the aggregate; its value is the executor's.");
    }

    [TestMethod]
    [DataRow("nosuchfn(1)", "no such function: nosuchfn")]
    [DataRow("NoSuchFn(1)", "no such function: NoSuchFn")]
    [DataRow("abs(1, 2)", "wrong number of arguments to function abs()")]
    [DataRow("ABS(1, 2)", "wrong number of arguments to function ABS()")]
    [DataRow("abs()", "wrong number of arguments to function abs()")]
    [DataRow("abs(*)", "wrong number of arguments to function abs()")]
    [DataRow("coalesce(*)", "wrong number of arguments to function coalesce()")]
    [DataRow("count(1, 2)", "wrong number of arguments to function count()")]
    [DataRow("abs(1) FILTER (WHERE 1)", "FILTER may not be used with non-aggregate abs()")]
    [DataRow("abs(1 ORDER BY 1)", "ORDER BY may not be used with non-aggregate abs()")]
    public void Evaluate_BadCall_IsSqlitesError(string sql, string expected)
    {
        string message = ErrorOf(sql, functions: Functions());

        Assert.AreEqual(expected, message);
    }
}
