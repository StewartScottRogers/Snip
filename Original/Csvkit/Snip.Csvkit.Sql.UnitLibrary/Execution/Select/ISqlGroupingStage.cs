using Snip.Csvkit.Sql.Ast.Statements;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>
/// Turns the rows a select core's FROM and WHERE kept into the frames its result columns and ORDER BY are computed over,
/// for a core with GROUP BY, HAVING or an aggregate function (<c>lang_select.html</c> section 2.4). Each frame is one
/// group's row, made with <see cref="SqlSelectFrame.WithAggregates"/>, and HAVING has already been applied.
/// </summary>
public interface ISqlGroupingStage
{
    /// <summary>Groups the rows.</summary>
    /// <param name="core">The select core.</param>
    /// <param name="rows">The rows FROM and WHERE kept, in scan order.</param>
    /// <param name="emptyRow">A row of NULLs, for an aggregate query over no rows.</param>
    /// <returns>One frame per group that HAVING keeps.</returns>
    IReadOnlyList<SqlSelectFrame> Group(SqlSelectCore core, IReadOnlyList<SqlSelectFrame> rows, SqlSelectFrame emptyRow);
}
