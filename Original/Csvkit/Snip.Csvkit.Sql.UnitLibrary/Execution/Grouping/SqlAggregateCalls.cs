using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Functions.Registry;

namespace Snip.Csvkit.Sql.Execution.Grouping;

/// <summary>
/// The aggregate calls of an aggregate query, in the order they are written: the result columns, then HAVING, then
/// ORDER BY, each call once (a repeat is the same call), none from inside a subquery, which is another statement.
/// </summary>
internal static class SqlAggregateCalls
{
    /// <summary>The aggregate calls in the expressions, each once, in the order of first appearance.</summary>
    internal static IReadOnlyList<SqlFunctionCallExpression> In(IEnumerable<SqlExpression?> expressions, SqlFunctionRegistry functions)
    {
        List<SqlFunctionCallExpression> calls = [];
        foreach (SqlExpression expression in expressions.OfType<SqlExpression>())
        {
            Collect(expression, functions, calls);
        }

        return calls;
    }

    private static void Collect(SqlExpression expression, SqlFunctionRegistry functions, List<SqlFunctionCallExpression> calls)
    {
        if (expression is SqlFunctionCallExpression call && SqlReferenceCheck.IsAggregateCall(call, functions))
        {
            AddOnce(call, calls);
            return;
        }

        foreach (SqlExpression child in SqlExpressionChildren.Of(expression))
        {
            Collect(child, functions, calls);
        }
    }

    private static void AddOnce(SqlFunctionCallExpression call, List<SqlFunctionCallExpression> calls)
    {
        if (!calls.Contains(call))
        {
            calls.Add(call);
        }
    }
}
