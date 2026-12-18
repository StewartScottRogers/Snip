using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Aggregations;

/// <summary>
/// agate's <c>Percentiles</c> (<c>agate/aggregations/percentiles.py</c>): a number column cut into 100 groups by the
/// "CDF" method, the 0th and 100th percentiles being the smallest and largest values.
/// </summary>
/// <param name="columnIndex">The column.</param>
public sealed class AgatePercentiles(int columnIndex) : AgateAggregation(columnIndex)
{
    /// <summary>Ports <c>validate</c>: only <c>Number</c> columns.</summary>
    /// <param name="table">The table.</param>
    public override void Validate(AgateTable table) =>
        RequireType(table, "Percentiles can only be applied to columns containing Number data.", typeof(AgateNumber));

    /// <summary>
    /// Ports <c>run</c>: 101 <c>None</c>s when there is no value; otherwise, over the sorted values, for each percentile
    /// <c>k = len(data) * (float(percentile) / 100)</c>, the value at <c>max(1, ceil(k))</c> when that is also
    /// <c>min(len(data), floor(k + 1))</c>, else the two values' mean.
    /// </summary>
    /// <param name="table">The table.</param>
    /// <returns>The 101 quantiles (<c>Quantiles</c>), each a <see cref="PythonDecimal"/> or <see langword="null"/>.</returns>
    public override object? Run(AgateTable table)
    {
        IReadOnlyList<object> data = AgateColumnValues.WithoutNullsSorted(table, ColumnIndex);
        if (data.Count == 0)
        {
            return new object?[101];
        }

        List<object?> quantiles = [data[0]];
        for (int percentile = 1; percentile < 100; percentile++)
        {
            double k = data.Count * (percentile / 100.0);
            int low = Math.Max(1, (int)Math.Ceiling(k));
            int high = Math.Min(data.Count, (int)Math.Floor(k + 1));
            quantiles.Add(low == high
                ? data[low - 1]
                : PythonDecimalArithmetic.Divide(PythonDecimalArithmetic.Add((PythonDecimal)data[low - 1], (PythonDecimal)data[high - 1]), 2));
        }

        quantiles.Add(data[^1]);
        return quantiles;
    }
}
