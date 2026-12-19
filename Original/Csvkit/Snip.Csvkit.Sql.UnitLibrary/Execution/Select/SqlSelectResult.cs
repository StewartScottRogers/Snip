using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>What a SELECT returned: its columns and every row.</summary>
/// <param name="Columns">The result columns, in order.</param>
/// <param name="Rows">The rows, each with one value per column, in the order SQLite returns them.</param>
public sealed record SqlSelectResult(IReadOnlyList<SqlSelectedColumn> Columns, IReadOnlyList<IReadOnlyList<SqlValue>> Rows)
{
    /// <summary>The result as a subquery's value: each column's affinity and collation, and the rows.</summary>
    /// <returns>The subquery result.</returns>
    /// <exception cref="SqlException">A column's explicit collation is unknown.</exception>
    public SqlSubqueryResult ToSubqueryResult() =>
        new([.. Columns.Select(column => new SqlSubqueryColumn(column.Affinity, column.FindCollation()))], Rows);
}
