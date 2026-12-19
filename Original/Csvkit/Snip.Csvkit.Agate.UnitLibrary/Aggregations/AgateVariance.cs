using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Aggregations;

/// <summary>agate's <c>Variance</c> (<c>agate/aggregations/variance.py</c>): the sample variance of a number column.</summary>
/// <param name="columnIndex">The column.</param>
public sealed class AgateVariance(int columnIndex) : AgateAggregation(columnIndex)
{
    /// <summary>Ports <c>validate</c>: only <c>Number</c> columns.</summary>
    /// <param name="table">The table.</param>
    public override void Validate(AgateTable table) =>
        RequireType(table, "Variance can only be applied to columns containing Number data.", typeof(AgateNumber));

    /// <summary>
    /// Ports <c>run</c>: <c>sum((n - mean) ** 2 for n in data) / (len(data) - 1)</c>, or <c>None</c> when there is no
    /// value; one value divides zero by zero and raises <c>InvalidOperation</c>.
    /// </summary>
    /// <param name="table">The table.</param>
    /// <returns>A <see cref="PythonDecimal"/>, or <see langword="null"/>.</returns>
    public override object? Run(AgateTable table)
    {
        IReadOnlyList<object> data = AgateColumnValues.WithoutNulls(table, ColumnIndex);
        if (data.Count == 0)
        {
            return null;
        }

        PythonDecimal mean = (PythonDecimal)new AgateMean(ColumnIndex).Run(table)!;
        object squares = AgateSum.PythonSum(data.Cast<PythonDecimal>().Select(value => PythonDecimalArithmetic.Square(PythonDecimalArithmetic.Subtract(value, mean))));
        return PythonDecimalArithmetic.Divide((PythonDecimal)squares, data.Count - 1);
    }
}
