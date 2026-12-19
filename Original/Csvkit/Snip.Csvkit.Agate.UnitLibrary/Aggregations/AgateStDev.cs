using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Aggregations;

/// <summary>agate's <c>StDev</c> (<c>agate/aggregations/stdev.py</c>): the sample standard deviation of a number column.</summary>
/// <param name="columnIndex">The column.</param>
public sealed class AgateStDev(int columnIndex) : AgateAggregation(columnIndex)
{
    /// <summary>Ports <c>validate</c>: only <c>Number</c> columns.</summary>
    /// <param name="table">The table.</param>
    public override void Validate(AgateTable table) =>
        RequireType(table, "StDev can only be applied to columns containing Number data.", typeof(AgateNumber));

    /// <summary>Ports <c>run</c>: <c>variance.sqrt()</c>, or <c>None</c> when the variance is <c>None</c>.</summary>
    /// <param name="table">The table.</param>
    /// <returns>A <see cref="PythonDecimal"/>, or <see langword="null"/>.</returns>
    public override object? Run(AgateTable table) =>
        new AgateVariance(ColumnIndex).Run(table) is PythonDecimal variance ? PythonDecimalArithmetic.Sqrt(variance) : null;
}
