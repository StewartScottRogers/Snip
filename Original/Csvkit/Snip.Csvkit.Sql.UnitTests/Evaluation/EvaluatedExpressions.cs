using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;
using Snip.Csvkit.Sql.UnitTests.Parsing.Expressions;
using Snip.Csvkit.Sql.UnitTests.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Evaluation;

/// <summary>
/// Parses an expression's text and evaluates it, so a test row reads as the sqlite3 shell's
/// <c>SELECT typeof(x) || ':' || x</c> (<see cref="StoredValues.Describe"/>): <c>integer:3</c>, <c>real:1.0</c>,
/// <c>text:a1</c>, <c>null</c>. Functions come from an empty registry unless the test gives one.
/// </summary>
internal static class EvaluatedExpressions
{
    internal static SqlValue Evaluate(string sql, FakeEvaluationScope? scope = null, SqlFunctionRegistry? functions = null) =>
        new SqlExpressionEvaluator(functions ?? new SqlFunctionRegistry()).Evaluate(ExpressionTrees.Parse(sql), scope ?? new FakeEvaluationScope());

    internal static string Describe(string sql, FakeEvaluationScope? scope = null, SqlFunctionRegistry? functions = null) =>
        StoredValues.Describe(Evaluate(sql, scope, functions));

    internal static string ErrorOf(string sql, FakeEvaluationScope? scope = null, SqlFunctionRegistry? functions = null) =>
        Assert.ThrowsExactly<SqlException>(() => Evaluate(sql, scope, functions)).Message;
}
