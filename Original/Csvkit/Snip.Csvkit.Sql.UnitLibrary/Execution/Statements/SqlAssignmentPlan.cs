using System.Globalization;
using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// One SET of an UPDATE: the columns it assigns and the value or row value it assigns them (<c>lang_update.html</c>).
/// <c>(a, b) = (x, y)</c> and <c>(a, b) = (SELECT x, y)</c> assign in order; a count that differs is
/// <c>N columns assigned M values</c> (observed).
/// </summary>
internal sealed class SqlAssignmentPlan
{
    private SqlAssignmentPlan(int[] targets, SqlExpression value)
    {
        Targets = targets;
        Value = value;
    }

    /// <summary>The columns assigned (<see cref="SqlColumnTargets"/>).</summary>
    internal int[] Targets { get; }

    /// <summary>The value, a row value or a subquery when several columns are assigned.</summary>
    internal SqlExpression Value { get; }

    /// <summary>Plans a SET; a column the table has not is <c>no such column: name</c>.</summary>
    internal static SqlAssignmentPlan Of(SqlTable table, SqlAssignment assignment) =>
        new(SqlColumnTargets.Of(table, assignment.Columns, "UPDATE", name => $"no such column: {name}"), assignment.Value);

    /// <summary>
    /// Checks that each row value has as many values as its SET has columns, which SQLite does before it looks up any table
    /// (observed); a subquery is checked when it runs.
    /// </summary>
    internal static void RequireMatchingCounts(IEnumerable<SqlAssignment> assignments)
    {
        foreach (SqlAssignment assignment in assignments)
        {
            RequireMatchingCount(assignment);
        }
    }

    private static void RequireMatchingCount(SqlAssignment assignment)
    {
        int columns = assignment.Columns.Count;
        int supplied = columns == 1 ? 1 : assignment.Value switch
        {
            SqlRowValueExpression row => row.Values.Count,
            SqlSubqueryExpression => columns,
            _ => 1,
        };
        if (supplied != columns)
        {
            throw Mismatch(columns, supplied);
        }
    }

    /// <summary>The values assigned, one per target, in the row the scope reads.</summary>
    internal SqlValue[] Evaluate(SqlExpressionEvaluator evaluator, ISqlEvaluationScope scope)
    {
        if (Targets.Length == 1)
        {
            return [evaluator.Evaluate(Value, scope)];
        }

        if (Value is SqlRowValueExpression row)
        {
            return [.. row.Values.Select(value => evaluator.Evaluate(value, scope))];
        }

        SqlSubqueryResult result = scope.RunSubquery(((SqlSubqueryExpression)Value).Select);
        if (result.Columns.Count != Targets.Length)
        {
            throw Mismatch(Targets.Length, result.Columns.Count);
        }

        return result.Rows.Count > 0 ? [.. result.Rows[0]] : [.. Targets.Select(_ => SqlValue.Null)];
    }

    private static SqlException Mismatch(int columns, int values) =>
        new(string.Create(CultureInfo.InvariantCulture, $"{columns} columns assigned {values} values"));
}
