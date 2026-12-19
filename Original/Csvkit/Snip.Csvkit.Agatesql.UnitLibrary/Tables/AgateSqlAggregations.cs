using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agatesql.Tables;

/// <summary>The three agate 1.14.2 aggregations <c>make_sql_table</c> runs over a column (table.py lines 200, 225 and 230).</summary>
internal static class AgateSqlAggregations
{
    /// <summary>Python's <c>decimal.getcontext().prec</c>, 28.</summary>
    private const int ContextPrecision = 28;

    /// <summary>The default context's <c>Emax</c>, 999999, which caps <c>normalize</c>'s exponent.</summary>
    private static readonly BigInteger ContextEmax = new(999999);

    /// <summary>Ports <c>HasNulls.run</c> (<c>agate/aggregations/has_nulls.py</c>): <c>None in column.values()</c>.</summary>
    /// <param name="table">The table.</param>
    /// <param name="column">The column's index.</param>
    /// <returns><see langword="true"/> when a row holds None in the column.</returns>
    public static bool HasNulls(AgateTable table, int column) => table.Rows.Any(row => row[column] is null);

    /// <summary>
    /// Ports <c>MaxLength.run</c> (<c>agate/aggregations/max_length.py</c> lines 31-43): the most code points in any
    /// value that is not None, or 0 when there is none.
    /// </summary>
    /// <param name="table">The table.</param>
    /// <param name="column">The index of a Text column.</param>
    /// <returns>The longest length.</returns>
    public static BigInteger MaxLength(AgateTable table, int column) =>
        table.Rows.Select(row => row[column]).OfType<string>().Select(CodePointCount).DefaultIfEmpty(0).Max();

    /// <summary>
    /// Ports <c>MaxPrecision.run</c> over <c>agate.utils.max_precision</c> (<c>agate/utils.py</c> lines 119-151): the
    /// most decimal places of any value's <c>normalize()</c>d form, NaNs and infinities skipped, cut so that whole and
    /// decimal places together stay within the context's 28 digits.
    /// </summary>
    /// <param name="table">The table.</param>
    /// <param name="column">The index of a Number column.</param>
    /// <returns>The most decimal places.</returns>
    /// <exception cref="PythonException"><c>ValueError</c> for a signalling NaN, which <c>math.isnan</c> refuses.</exception>
    public static BigInteger MaxPrecision(AgateTable table, int column)
    {
        BigInteger maxWholePlaces = BigInteger.One;
        BigInteger maxDecimalPlaces = BigInteger.Zero;
        foreach (PythonDecimal value in table.Rows.Select(row => row[column]).OfType<PythonDecimal>().Where(IsFinite))
        {
            (int digits, BigInteger exponent) = Normalize(value);
            maxWholePlaces = BigInteger.Max(maxWholePlaces, digits + exponent);
            maxDecimalPlaces = BigInteger.Max(maxDecimalPlaces, -exponent);
        }

        return maxWholePlaces + maxDecimalPlaces > ContextPrecision ? ContextPrecision - maxWholePlaces : maxDecimalPlaces;
    }

    /// <summary>Line 132: <c>math.isnan(value) or math.isinf(value)</c> skips a value; a signalling NaN raises.</summary>
    private static bool IsFinite(PythonDecimal value) => value.Kind switch
    {
        PythonDecimalKind.SignalingNaN => throw new PythonException("ValueError", "cannot convert signaling NaN to float"),
        PythonDecimalKind.Finite => true,
        _ => false,
    };

    /// <summary>
    /// <c>Decimal.normalize()</c> of a value agate already rounded to the context: zero is <c>0E0</c>; otherwise
    /// trailing zeroes leave the coefficient while the exponent stays below <c>Emax</c>.
    /// </summary>
    private static (int Digits, BigInteger Exponent) Normalize(PythonDecimal value)
    {
        if (value.Coefficient == "0")
        {
            return (1, BigInteger.Zero);
        }

        int trailingZeroes = value.Coefficient.Length - value.Coefficient.TrimEnd('0').Length;
        BigInteger stripped = BigInteger.Min(trailingZeroes, BigInteger.Max(BigInteger.Zero, ContextEmax - value.Exponent));
        return (value.Coefficient.Length - (int)stripped, value.Exponent + stripped);
    }

    /// <summary>Python's <c>len()</c> of a <c>str</c>: code points; a lone surrogate counts as one.</summary>
    private static int CodePointCount(string text) => text.EnumerateRunes().Count();
}
