using System.Numerics;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Aggregations;

/// <summary>
/// agate's <c>MaxPrecision</c> (<c>agate/aggregations/max_precision.py</c>) over <c>utils.max_precision</c>
/// (<c>agate/utils.py</c> lines 119-150): the most decimal places of any value in a number column.
/// </summary>
/// <param name="columnIndex">The column.</param>
public sealed class AgateMaxPrecision(int columnIndex) : AgateAggregation(columnIndex)
{
    /// <summary>Ports <c>validate</c>: only <c>Number</c> columns.</summary>
    /// <param name="table">The table.</param>
    public override void Validate(AgateTable table) =>
        RequireType(table, "MaxPrecision can only be applied to columns containing Number data.", typeof(AgateNumber));

    /// <summary>
    /// Ports <c>max_precision</c>: skipping NaNs and infinities, the largest count of places after the point of any
    /// value <c>normalize()</c>d, held so whole and decimal places together stay within the 28-digit precision.
    /// </summary>
    /// <param name="table">The table.</param>
    /// <returns>An <see cref="int"/>.</returns>
    public override object? Run(AgateTable table)
    {
        BigInteger maxWholePlaces = 1;
        BigInteger maxDecimalPlaces = 0;
        foreach (PythonDecimal value in AgateColumnValues.WithoutNulls(table, ColumnIndex).Cast<PythonDecimal>().Where(value => value.Kind == PythonDecimalKind.Finite))
        {
            (string digits, BigInteger exponent) = PythonDecimalArithmetic.Normalize(value);
            BigInteger exponentPlaces = -exponent;
            maxWholePlaces = BigInteger.Max(maxWholePlaces, digits.Length - exponentPlaces);
            maxDecimalPlaces = BigInteger.Max(maxDecimalPlaces, exponentPlaces);
        }

        if (maxWholePlaces + maxDecimalPlaces > 28)
        {
            maxDecimalPlaces = 28 - maxWholePlaces;
        }

        return (int)maxDecimalPlaces;
    }
}
