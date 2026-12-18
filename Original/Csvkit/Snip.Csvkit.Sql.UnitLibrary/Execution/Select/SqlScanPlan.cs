using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>Every row of one table or subquery, in its own order, placed at its offset.</summary>
/// <param name="offset">Where the source's first column sits in the row.</param>
/// <param name="rows">The source's rows; none for a SELECT without FROM's single row of no values.</param>
internal sealed class SqlScanPlan(int offset, IReadOnlyList<IReadOnlyList<SqlValue>> rows) : SqlJoinPlan
{
    /// <summary>A SELECT without FROM: one row of no values.</summary>
    internal static SqlScanPlan SingleRow { get; } = new(0, [[]]);

    /// <inheritdoc/>
    internal override IEnumerable<SqlValue[]> Rows(int width, Func<SqlExpression, SqlValue[], bool> holds) => rows.Select(source =>
    {
        SqlValue[] row = new SqlValue[width];
        Array.Fill(row, SqlValue.Null);
        source.ToArray().CopyTo(row, offset);
        return row;
    });

    /// <inheritdoc/>
    internal override IEnumerable<SqlExpression> Conditions() => [];
}
