using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Aggregations;

/// <summary>agate's <c>Sum</c> (<c>agate/aggregations/sum.py</c>): the sum of a number or timedelta column.</summary>
/// <param name="columnIndex">The column.</param>
public sealed class AgateSum(int columnIndex) : AgateAggregation(columnIndex)
{
    /// <summary>Ports <c>validate</c>: only <c>Number</c> and <c>TimeDelta</c> columns.</summary>
    /// <param name="table">The table.</param>
    public override void Validate(AgateTable table) =>
        RequireType(table, "Sum can only be applied to columns containing Number or TimeDelta data.", typeof(AgateNumber), typeof(AgateTimeDelta));

    /// <summary>
    /// Ports <c>run</c>: <c>sum(values_without_nulls(), start)</c>, <c>start</c> being <c>timedelta()</c> for a
    /// <c>TimeDelta</c> column and the <c>int</c> 0 otherwise (so a column with no number sums to the <c>int</c> 0).
    /// </summary>
    /// <param name="table">The table.</param>
    /// <returns>A <see cref="PythonDecimal"/>, a <see cref="PythonTimeDelta"/> or the <see cref="int"/> 0.</returns>
    public override object? Run(AgateTable table)
    {
        ArgumentNullException.ThrowIfNull(table);
        IReadOnlyList<object> data = AgateColumnValues.WithoutNulls(table, ColumnIndex);
        return table.ColumnTypes[ColumnIndex] is AgateTimeDelta
            ? data.Cast<PythonTimeDelta>().Aggregate(new PythonTimeDelta(0, 0, 0), PythonTimeDeltaArithmetic.Add)
            : PythonSum(data.Cast<PythonDecimal>());
    }

    /// <summary>
    /// Python's <c>sum(values)</c> over decimals: the <c>int</c> 0 when there are none; otherwise <c>0 + first</c>
    /// (<c>Decimal.__radd__</c>, so <c>first + Decimal(0)</c>), then each later value added in turn.
    /// </summary>
    /// <param name="values">The decimals.</param>
    /// <returns>The <see cref="int"/> 0 or a <see cref="PythonDecimal"/>.</returns>
    public static object PythonSum(IEnumerable<PythonDecimal> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        PythonDecimal? total = null;
        foreach (PythonDecimal value in values)
        {
            total = total is null ? PythonDecimalArithmetic.Add(value, PythonDecimalArithmetic.Zero) : PythonDecimalArithmetic.Add(total, value);
        }

        return total is null ? 0 : total;
    }
}
