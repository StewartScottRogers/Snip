using Snip.Csvkit.Agate.Table;

namespace Snip.Csvkit.Agate.Aggregations;

/// <summary>
/// agate's <c>Count(column_name)</c> (<c>agate/aggregations/count.py</c>), given a column and no value: the number of
/// values that are not <c>None</c>.
/// </summary>
/// <param name="columnIndex">The column.</param>
public sealed class AgateCount(int columnIndex) : AgateAggregation(columnIndex)
{
    /// <summary>Ports <c>run</c>: <c>len(values_without_nulls())</c>.</summary>
    /// <param name="table">The table.</param>
    /// <returns>An <see cref="int"/>.</returns>
    public override object? Run(AgateTable table) => AgateColumnValues.WithoutNulls(table, ColumnIndex).Count;
}
