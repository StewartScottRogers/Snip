using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>
/// Turns the rows a select core's FROM and WHERE kept into the frames its result columns and ORDER BY are computed over,
/// for an aggregate query: a core with GROUP BY or an aggregate function in its result columns (<c>lang_select.html</c>
/// section 2.4). Each frame is one group's row, made with <see cref="SqlSelectFrame.WithAggregates"/>, and HAVING has
/// already been applied. The executor has checked every name but GROUP BY's.
/// </summary>
public interface ISqlGroupingStage
{
    /// <summary>Groups the rows.</summary>
    /// <param name="core">The select core.</param>
    /// <param name="orderBy">The statement's ORDER BY terms, whose aggregate calls the groups compute too.</param>
    /// <param name="rows">The rows FROM and WHERE kept, in scan order.</param>
    /// <param name="emptyRow">A row of NULLs, for an aggregate query over no rows.</param>
    /// <returns>One frame per group that HAVING keeps.</returns>
    IReadOnlyList<SqlSelectFrame> Group(SqlSelectCore core, IReadOnlyList<SqlOrderingTerm> orderBy, IReadOnlyList<SqlSelectFrame> rows, SqlSelectFrame emptyRow);
}
