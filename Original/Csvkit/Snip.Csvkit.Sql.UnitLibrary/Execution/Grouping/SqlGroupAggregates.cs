using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Grouping;

/// <summary>One group's aggregate values, each computed the first time it is asked for and then kept.</summary>
/// <param name="run">Computes a call over rows.</param>
/// <param name="rows">The group's rows, in scan order.</param>
internal sealed class SqlGroupAggregates(SqlAggregateRun run, IReadOnlyList<SqlSelectFrame> rows)
{
    private readonly Dictionary<SqlFunctionCallExpression, SqlValue> values = [];

    /// <summary>A call's value for the group.</summary>
    internal SqlValue ValueOf(SqlFunctionCallExpression call)
    {
        if (!values.TryGetValue(call, out SqlValue? value))
        {
            value = run.Compute(call, rows);
            values[call] = value;
        }

        return value;
    }

    /// <summary>
    /// The row the group's bare columns read (<c>lang_select.html</c> section 2.5): with a <c>min()</c> or <c>max()</c>
    /// call that decides it, the row that call took; else the group's first row (observed, sqlite3 3.50.4); for a group
    /// of no rows, <paramref name="emptyRow"/>.
    /// </summary>
    internal SqlSelectFrame BareRow(SqlFunctionCallExpression? deciding, SqlSelectFrame emptyRow)
    {
        SqlSelectFrame first = rows.Count > 0 ? rows[0] : emptyRow;
        if (deciding is null)
        {
            return first;
        }

        (SqlValue value, SqlSelectFrame? bareRow) = run.ComputeWithBareRow(deciding, rows);
        values[deciding] = value;
        return bareRow ?? first;
    }
}
