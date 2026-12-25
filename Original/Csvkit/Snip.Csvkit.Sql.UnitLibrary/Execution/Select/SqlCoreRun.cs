using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>
/// Runs one select core with its statement's ORDER BY and LIMIT, in <c>lang_select.html</c> section 2's order: the FROM
/// clause's rows, those WHERE holds for, grouped if the core groups, each turned into a result row, DISTINCT, ORDER BY,
/// then OFFSET and LIMIT.
/// </summary>
internal static class SqlCoreRun
{
    /// <summary>Runs the core.</summary>
    /// <exception cref="SqlException">SQLite would report an error.</exception>
    internal static SqlSelectResult Run(SqlSelectCore core, SqlSelectStatement statement, SqlSelectExecutor executor, ISqlEvaluationScope? outer)
    {
        SqlCorePlan plan = SqlCorePlan.Make(core, statement, executor, outer);
        if (executor.Environment.Correlation is not null)
        {
            return new SqlSelectResult(plan.Projection.Columns, []);
        }

        SqlLimitClause limit = SqlLimitClause.Evaluate(statement.Limit, statement.Offset, plan.NoSources);
        IReadOnlyList<SqlSelectFrame> frames = FramesOf(plan, RowsFor(plan, executor));

        // Observed: the columns of a row that LIMIT or OFFSET leaves out are not computed, so that a RAISE there does nothing, unless
        // DISTINCT or ORDER BY has to compare them.
        IEnumerable<SqlOutputRow> output = plan.KeepsEveryRowInOrder && !executor.Environment.ChecksNamesOnly
            ? limit.Apply(frames).Select(frame => OutputOf(frame, plan))
            : limit.Apply(Ordered(plan, [.. frames.Select(frame => OutputOf(frame, plan))]));
        return new SqlSelectResult(plan.Projection.Columns, [.. output.Select(row => (IReadOnlyList<SqlValue>)row.Values)]);
    }

    private static List<SqlSelectFrame> RowsFor(SqlCorePlan plan, SqlSelectExecutor executor) =>
        executor.Environment.ChecksNamesOnly ? RowOfNulls(plan, executor.Evaluator) : RowsOf(plan, executor.Evaluator);

    // Each condition is evaluated for the names in its subqueries alone.
    private static List<SqlSelectFrame> RowOfNulls(SqlCorePlan plan, SqlExpressionEvaluator evaluator)
    {
        SqlSelectFrame row = new(plan.Filters, plan.Relation.NullRow());
        foreach (SqlExpression condition in plan.Joins.Conditions())
        {
            evaluator.IsTrue(condition, row);
        }

        if (plan.Core.Where is SqlExpression where)
        {
            evaluator.IsTrue(where, row);
        }

        return [row];
    }

    private static List<SqlSelectFrame> RowsOf(SqlCorePlan plan, SqlExpressionEvaluator evaluator)
    {
        bool Holds(SqlExpression condition, SqlValue[] row) => evaluator.IsTrue(condition, new SqlSelectFrame(plan.Filters, row)) == true;
        SqlExpression? where = plan.Core.Where;
        return [.. JoinsFor(plan, evaluator).Rows(plan.Relation.Width, Holds).Where(row => where is null || Holds(where, row)).Select(row => new SqlSelectFrame(plan.Filters, row))];
    }

    // The rows of one table that a key in WHERE leaves, else every row of the FROM clause.
    private static SqlJoinPlan JoinsFor(SqlCorePlan plan, SqlExpressionEvaluator evaluator)
    {
        if (plan.Core.Where is not SqlExpression where || plan.Joins is not SqlScanPlan { KeyedRows: ISqlKeyedRows table } scan)
        {
            return plan.Joins;
        }

        SqlSelectFrame names = new(plan.Filters, plan.Relation.NullRow());
        return new SqlKeyLookup(evaluator, names, table, names.PlaceOf).Find(where) is IReadOnlyList<long> found ? scan.Of(found) : scan;
    }

    private static IReadOnlyList<SqlSelectFrame> FramesOf(SqlCorePlan plan, List<SqlSelectFrame> rows) =>
        plan.Grouping is null ? rows : plan.Grouping.Group(plan.Core, plan.OrderBy, rows, new SqlSelectFrame(plan.Filters, plan.Relation.NullRow()));

    private static IEnumerable<SqlOutputRow> Ordered(SqlCorePlan plan, List<SqlOutputRow> output)
    {
        List<SqlOutputRow> distinct = plan.Distinct is null ? output : plan.Distinct.KeepFirst(output);
        return plan.Ordering.IsEmpty ? distinct : distinct.Order(plan.Ordering);
    }

    private static SqlOutputRow OutputOf(SqlSelectFrame frame, SqlCorePlan plan)
    {
        SqlValue[] values = plan.Projection.Evaluate(frame.In(plan.Sources));
        return new SqlOutputRow(values, plan.Ordering.KeysOf(frame, values));
    }
}
