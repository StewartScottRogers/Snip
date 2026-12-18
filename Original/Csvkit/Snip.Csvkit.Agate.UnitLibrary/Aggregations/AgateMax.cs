using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Aggregations;

/// <summary>agate's <c>Max</c> (<c>agate/aggregations/max.py</c>): the largest value of a date, datetime, number or timedelta column.</summary>
/// <param name="columnIndex">The column.</param>
public sealed class AgateMax(int columnIndex) : AgateAggregation(columnIndex)
{
    /// <summary>Ports <c>validate</c>, whose message names <c>Min</c> in agate 1.14.2.</summary>
    /// <param name="table">The table.</param>
    public override void Validate(AgateTable table) =>
        RequireType(table, "Min can only be applied to columns containing DateTime, Date or Number data.", typeof(AgateDate), typeof(AgateDateTime), typeof(AgateNumber), typeof(AgateTimeDelta));

    /// <summary>Ports <c>run</c>: <c>max(data)</c>, or <c>None</c> when there is no value.</summary>
    /// <param name="table">The table.</param>
    /// <returns>The largest value, or <see langword="null"/>.</returns>
    public override object? Run(AgateTable table)
    {
        IReadOnlyList<object> data = AgateColumnValues.WithoutNulls(table, ColumnIndex);
        return data.Count > 0 ? AgateColumnValues.Extreme(data, 1) : null;
    }
}
