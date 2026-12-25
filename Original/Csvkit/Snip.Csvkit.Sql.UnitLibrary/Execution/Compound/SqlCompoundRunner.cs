using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Execution.Select;

namespace Snip.Csvkit.Sql.Execution.Compound;

/// <summary>
/// The <see cref="ISqlCompoundRunner"/> that runs <c>UNION</c>, <c>UNION ALL</c>, <c>INTERSECT</c> and <c>EXCEPT</c> as
/// SQLite 3.50.4 does (<c>lang_select.html</c> sections 3 to 5): each SELECT runs on its own, left to right, grouped from
/// the left; sides of different widths are <c>SELECTs to the left and right of OPERATOR do not have the same number of
/// result columns</c>; then the operators (<see cref="SqlCompoundOperation"/>), ORDER BY
/// (<see cref="SqlCompoundOrdering"/>), and LIMIT and OFFSET over the whole.
/// </summary>
public sealed class SqlCompoundRunner : ISqlCompoundRunner
{
    /// <inheritdoc/>
    /// <exception cref="SqlException">SQLite would report an error.</exception>
    public SqlSelectResult Run(SqlSelectStatement select, SqlSelectExecutor executor, ISqlEvaluationScope? outer)
    {
        ArgumentNullException.ThrowIfNull(select);
        ArgumentNullException.ThrowIfNull(executor);
        (SqlSelectResult combined, IReadOnlyList<SqlSelectedColumn> collating) = Combine(select.Body, executor, outer, select.OrderBy.Count > 0);
        SqlSelectFrame noSources = new(new SqlFrameContext(executor, SqlRelation.Empty, outer), []);
        SqlCompoundOrdering ordering = SqlCompoundOrdering.Plan(select.OrderBy, [.. PartsOf(select.Body)], collating, noSources);
        if (executor.Environment.Correlation is not null)
        {
            SqlReferenceCheck check = executor.NewReferenceCheck();
            check.Check(select.Limit, noSources, aggregatesAllowed: false);
            check.Check(select.Offset, noSources, aggregatesAllowed: false);
            return combined;
        }

        SqlLimitClause limit = SqlLimitClause.Evaluate(select.Limit, select.Offset, noSources);
        return combined with { Rows = [.. limit.Apply(ordering.Apply(combined.Rows))] };
    }

    // The result, and the columns whose collations compare its rows.
    private static (SqlSelectResult Result, IReadOnlyList<SqlSelectedColumn> Collating) Combine(SqlSelectBody body, SqlSelectExecutor executor, ISqlEvaluationScope? outer, bool ordered)
    {
        if (body is not SqlCompoundSelect compound)
        {
            SqlSelectResult part = executor.ExecuteBody(body, outer);
            return (part, part.Columns);
        }

        (SqlSelectResult left, IReadOnlyList<SqlSelectedColumn> leftCollating) = Combine(compound.Left, executor, outer, ordered);
        (SqlSelectResult right, IReadOnlyList<SqlSelectedColumn> rightCollating) = Combine(compound.Right, executor, outer, ordered);
        if (left.Columns.Count != right.Columns.Count)
        {
            throw new SqlException($"SELECTs to the left and right of {SqlCompoundOperation.TextOf(compound.Operator)} do not have the same number of result columns");
        }

        SqlSelectedColumn[] collating = SqlCompoundColumns.CollatingOf(leftCollating, rightCollating);
        SqlRowComparer comparer = new(compound.Operator == SqlCompoundOperator.UnionAll ? [] : SqlCompoundColumns.ComparersOf(collating));
        SqlSelectResult result = new(SqlCompoundColumns.Of(left.Columns, right.Columns), SqlCompoundOperation.Apply(compound.Operator, left.Rows, right.Rows, comparer, ordered));
        return (result, collating);
    }

    private static IEnumerable<SqlSelectBody> PartsOf(SqlSelectBody body) =>
        body is SqlCompoundSelect compound ? [.. PartsOf(compound.Left), .. PartsOf(compound.Right)] : [body];
}
