using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>Every row of one table or subquery, in its own order, placed at its offset.</summary>
/// <param name="offset">Where the source's first column sits in the row.</param>
/// <param name="rows">The source's rows; none for a SELECT without FROM's single row of no values.</param>
/// <param name="rowIds">The rows' rowids, each put after its row's last value, or null to leave them out.</param>
internal sealed class SqlScanPlan(int offset, IReadOnlyList<IReadOnlyList<SqlValue>> rows, IEnumerable<long>? rowIds = null) : SqlJoinPlan
{
    /// <summary>A SELECT without FROM: one row of no values.</summary>
    internal static SqlScanPlan SingleRow { get; } = new(0, [[]]);

    /// <summary>What finds the source's rows by key, or null when nothing does.</summary>
    internal ISqlKeyedRows? KeyedRows { get; init; }

    /// <summary>The same plan over only some of the rows of <see cref="KeyedRows"/>, in the order given.</summary>
    internal SqlScanPlan Of(IReadOnlyList<long> found) => new(offset, [.. found.Select(KeyedRows!.RowOf)], rowIds is null ? null : found);

    /// <inheritdoc/>
    internal override IEnumerable<SqlValue[]> Rows(int width, Func<SqlExpression, SqlValue[], bool> holds) => rowIds is null
        ? rows.Select(source => Place(source, width))
        : rows.Zip(rowIds, (source, rowId) =>
        {
            SqlValue[] row = Place(source, width);
            row[offset + source.Count] = SqlValue.FromInteger(rowId);
            return row;
        });

    /// <inheritdoc/>
    internal override IEnumerable<SqlExpression> Conditions() => [];

    private SqlValue[] Place(IReadOnlyList<SqlValue> source, int width)
    {
        SqlValue[] row = new SqlValue[width];
        Array.Fill(row, SqlValue.Null);
        source.ToArray().CopyTo(row, offset);
        return row;
    }
}
