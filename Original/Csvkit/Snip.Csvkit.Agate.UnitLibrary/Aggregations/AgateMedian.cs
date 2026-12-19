using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Aggregations;

/// <summary>agate's <c>Median</c> (<c>agate/aggregations/median.py</c>): the 50th of <see cref="AgatePercentiles"/>.</summary>
/// <param name="columnIndex">The column.</param>
public sealed class AgateMedian(int columnIndex) : AgateAggregation(columnIndex)
{
    /// <summary>Ports <c>validate</c>: only <c>Number</c> columns.</summary>
    /// <param name="table">The table.</param>
    public override void Validate(AgateTable table) =>
        RequireType(table, "Median can only be applied to columns containing Number data.", typeof(AgateNumber));

    /// <summary>Ports <c>run</c>: <c>percentiles[50]</c>.</summary>
    /// <param name="table">The table.</param>
    /// <returns>A <see cref="PythonDecimal"/>, or <see langword="null"/> when there is no value.</returns>
    public override object? Run(AgateTable table) => ((IReadOnlyList<object?>)new AgatePercentiles(ColumnIndex).Run(table)!)[50];
}
