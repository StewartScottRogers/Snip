using Snip.Csvkit.Agate.Table;

namespace Snip.Csvkit.Agate.Aggregations;

/// <summary>agate's <c>HasNulls</c> (<c>agate/aggregations/has_nulls.py</c>): whether the column holds a <c>None</c>.</summary>
/// <param name="columnIndex">The column.</param>
public sealed class AgateHasNulls(int columnIndex) : AgateAggregation(columnIndex)
{
    /// <summary>Ports <c>run</c>: <c>None in table.columns[...].values()</c>.</summary>
    /// <param name="table">The table.</param>
    /// <returns>A <see cref="bool"/>.</returns>
    public override object? Run(AgateTable table) => AgateColumnValues.Values(table, ColumnIndex).Contains(null);
}
