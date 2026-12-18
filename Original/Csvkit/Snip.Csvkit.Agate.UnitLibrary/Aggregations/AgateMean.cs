using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Aggregations;

/// <summary>agate's <c>Mean</c> (<c>agate/aggregations/mean.py</c>): the mean of a number or timedelta column.</summary>
/// <param name="columnIndex">The column.</param>
public sealed class AgateMean(int columnIndex) : AgateAggregation(columnIndex)
{
    /// <summary>Ports <c>validate</c>: only <c>Number</c> and <c>TimeDelta</c> columns.</summary>
    /// <param name="table">The table.</param>
    public override void Validate(AgateTable table) =>
        RequireType(table, "Mean can only be applied to columns containing Number or TimeDelta data.", typeof(AgateNumber), typeof(AgateTimeDelta));

    /// <summary>Ports <c>run</c>: <c>Sum</c> divided by the number of values, or <c>None</c> when there is none.</summary>
    /// <param name="table">The table.</param>
    /// <returns>A <see cref="PythonDecimal"/>, a <see cref="PythonTimeDelta"/>, or <see langword="null"/>.</returns>
    public override object? Run(AgateTable table)
    {
        int count = AgateColumnValues.WithoutNulls(table, ColumnIndex).Count;
        if (count == 0)
        {
            return null;
        }

        object? total = new AgateSum(ColumnIndex).Run(table);
        return total is PythonTimeDelta timeDelta
            ? PythonTimeDeltaArithmetic.Divide(timeDelta, count)
            : PythonDecimalArithmetic.Divide((PythonDecimal)total!, count);
    }
}
