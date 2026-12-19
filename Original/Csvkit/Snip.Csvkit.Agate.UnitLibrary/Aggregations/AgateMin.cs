using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Aggregations;

/// <summary>agate's <c>Min</c> (<c>agate/aggregations/min.py</c>): the smallest value of a date, datetime, number or timedelta column.</summary>
/// <param name="columnIndex">The column.</param>
public sealed class AgateMin(int columnIndex) : AgateAggregation(columnIndex)
{
    /// <summary>Ports <c>validate</c>: only <c>Date</c>, <c>DateTime</c>, <c>Number</c> and <c>TimeDelta</c> columns.</summary>
    /// <param name="table">The table.</param>
    public override void Validate(AgateTable table) =>
        RequireType(table, "Min can only be applied to columns containing DateTime, Date or Number data.", typeof(AgateDate), typeof(AgateDateTime), typeof(AgateNumber), typeof(AgateTimeDelta));

    /// <summary>Ports <c>run</c>: <c>min(data)</c>, or <c>None</c> when there is no value.</summary>
    /// <param name="table">The table.</param>
    /// <returns>The smallest value, or <see langword="null"/>.</returns>
    public override object? Run(AgateTable table)
    {
        IReadOnlyList<object> data = AgateColumnValues.WithoutNulls(table, ColumnIndex);
        return data.Count > 0 ? AgateColumnValues.Extreme(data, -1) : null;
    }
}
