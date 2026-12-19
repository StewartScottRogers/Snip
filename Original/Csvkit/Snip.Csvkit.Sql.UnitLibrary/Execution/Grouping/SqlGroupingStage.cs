using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Execution.Select;

namespace Snip.Csvkit.Sql.Execution.Grouping;

/// <summary>
/// The <see cref="ISqlGroupingStage"/> that runs an aggregate query as SQLite 3.50.4 does (<c>lang_select.html</c>
/// sections 2.4 and 2.5, <c>lang_aggfunc.html</c>): GROUP BY (<see cref="SqlGroupByPlan"/>), or one group of every row
/// (a row of NULLs when there is none) without it; each aggregate call computed over its group; bare columns read from
/// one row of the group; then HAVING. After GROUP BY's names, a DISTINCT aggregate call with other than one argument is
/// <c>DISTINCT aggregates must have exactly one argument</c> (observed).
/// </summary>
public sealed class SqlGroupingStage : ISqlGroupingStage
{
    /// <inheritdoc/>
    /// <exception cref="SqlException">A GROUP BY term is wrong, or SQLite would report another error.</exception>
    public IReadOnlyList<SqlSelectFrame> Group(SqlSelectCore core, IReadOnlyList<SqlOrderingTerm> orderBy, IReadOnlyList<SqlSelectFrame> rows, SqlSelectFrame emptyRow)
    {
        ArgumentNullException.ThrowIfNull(core);
        ArgumentNullException.ThrowIfNull(orderBy);
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(emptyRow);
        SqlSelectFrame resolver = emptyRow.In(emptyRow.Context with { ResolvesOnly = true });
        SqlGroupByPlan groupBy = SqlGroupByPlan.Make(core, resolver);
        IReadOnlyList<SqlFunctionCallExpression> calls = SqlAggregateCalls.In(ExpressionsOf(core, orderBy), resolver.Context.Executor.Environment.Functions);
        RequireOneDistinctArgument(calls);
        SqlFunctionCallExpression? deciding = calls.LastOrDefault(IsMinOrMax);
        SqlAggregateRun run = new(resolver);
        IEnumerable<IReadOnlyList<SqlSelectFrame>> groups = core.GroupBy.Count == 0 ? [rows] : groupBy.Partition(rows);
        return [.. groups.Select(group => FrameOf(new SqlGroupAggregates(run, group), deciding, emptyRow)).Where(frame => IsKept(core.Having, frame))];
    }

    private static SqlSelectFrame FrameOf(SqlGroupAggregates aggregates, SqlFunctionCallExpression? deciding, SqlSelectFrame emptyRow) =>
        aggregates.BareRow(deciding, emptyRow).WithAggregates(aggregates.ValueOf);

    private static bool IsKept(SqlExpression? having, SqlSelectFrame frame) =>
        having is null || frame.Context.Executor.Evaluator.IsTrue(having, frame) == true;

    // lang_select.html section 2.5: the special processing is for the built-in min() and max() of one argument; of
    // several, the last written decides (observed, sqlite3 3.50.4).
    private static bool IsMinOrMax(SqlFunctionCallExpression call) =>
        call.Arguments.Count == 1 && (SqlNames.Match(call.Name, "min") || SqlNames.Match(call.Name, "max"));

    private static IEnumerable<SqlExpression?> ExpressionsOf(SqlSelectCore core, IReadOnlyList<SqlOrderingTerm> orderBy) =>
        [.. core.Columns.OfType<SqlExpressionResultColumn>().Select(column => column.Expression), core.Having, .. orderBy.Select(term => term.Expression)];

    private static void RequireOneDistinctArgument(IEnumerable<SqlFunctionCallExpression> calls)
    {
        if (calls.Any(call => call.IsDistinct && call.Arguments.Count != 1))
        {
            throw new SqlException("DISTINCT aggregates must have exactly one argument");
        }
    }
}
