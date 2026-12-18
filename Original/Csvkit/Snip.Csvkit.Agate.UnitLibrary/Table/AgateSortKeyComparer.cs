using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Table;

/// <summary>
/// The order <c>sorted</c> gives the sort keys of agate 1.14.2's <c>Table.order_by</c> (<c>agate/table/order_by.py</c>
/// lines 30-45): tuples compared element by element, a <c>None</c> replaced by <c>utils.NullOrder()</c>
/// (<c>agate/utils.py</c> lines 40-53), which equals another null and is greater than every value. Values compare
/// as Python compares them: <c>str</c> by code point, <c>bool</c>, <c>Decimal</c>, <c>date</c>,
/// <c>datetime</c> and <c>timedelta</c>.
/// </summary>
public static class AgateSortKeyComparer
{
    /// <summary>CPython's <c>TypeError</c> text when a naive and an aware <c>datetime</c> are ordered (<c>Modules/_datetimemodule.c</c>).</summary>
    internal const string NaiveAwareMessage = "can't compare offset-naive and offset-aware datetimes";

    /// <summary>Compares two keys as tuples: the first unequal elements decide.</summary>
    /// <param name="left">The left key.</param>
    /// <param name="right">The right key, as long as the left.</param>
    /// <returns>Negative, zero or positive.</returns>
    /// <exception cref="PythonException"><c>decimal.InvalidOperation</c> for a NaN, or <c>TypeError</c> for a naive and an aware datetime.</exception>
    public static int CompareKeys(IReadOnlyList<object?> left, IReadOnlyList<object?> right)
    {
        for (int index = 0; index < left.Count; index++)
        {
            int comparison = CompareValues(left[index], right[index]);
            if (comparison != 0)
            {
                return comparison;
            }
        }

        return 0;
    }

    /// <summary>Compares two key elements, a <see langword="null"/> standing for <c>NullOrder</c>.</summary>
    /// <param name="left">The left element.</param>
    /// <param name="right">The right element, of the left's type or <see langword="null"/>.</param>
    /// <returns>Negative, zero or positive.</returns>
    public static int CompareValues(object? left, object? right)
    {
        if (left is null || right is null)
        {
            return (left is null).CompareTo(right is null);
        }

        return left switch
        {
            string text => PythonStrSorting.CompareCodePoints(text, (string)right),
            bool flag => flag.CompareTo((bool)right),
            PythonDecimal number => CompareDecimals(number, (PythonDecimal)right),
            PythonDate date => date.Value.CompareTo(((PythonDate)right).Value),
            PythonDateTime dateTime => CompareDateTimes(dateTime, (PythonDateTime)right),
            _ => CompareTimeDeltas((PythonTimeDelta)left, (PythonTimeDelta)right),
        };
    }

    /// <summary>
    /// <c>Decimal.__lt__</c>: a NaN raises <c>InvalidOperation</c> (CPython's <c>_decimal</c> signals it for an
    /// ordering comparison); otherwise by sign, then magnitude, an infinity past every finite value.
    /// </summary>
    internal static int CompareDecimals(PythonDecimal left, PythonDecimal right)
    {
        if (IsNaN(left) || IsNaN(right))
        {
            throw new PythonException("decimal.InvalidOperation", "[<class 'decimal.InvalidOperation'>]");
        }

        int leftSign = Sign(left);
        int rightSign = Sign(right);
        return leftSign != rightSign || leftSign == 0 ? leftSign.CompareTo(rightSign) : leftSign * CompareMagnitudes(left, right);
    }

    private static bool IsNaN(PythonDecimal value) => value.Kind is PythonDecimalKind.QuietNaN or PythonDecimalKind.SignalingNaN;

    private static int Sign(PythonDecimal value)
    {
        if (value.Kind == PythonDecimalKind.Finite && value.Coefficient.TrimStart('0').Length == 0)
        {
            return 0;
        }

        return value.IsNegative ? -1 : 1;
    }

    /// <summary>Compares two nonzero values' magnitudes: an infinity is largest, then the adjusted exponent, then the digits.</summary>
    private static int CompareMagnitudes(PythonDecimal left, PythonDecimal right)
    {
        bool leftInfinite = left.Kind == PythonDecimalKind.Infinity;
        bool rightInfinite = right.Kind == PythonDecimalKind.Infinity;
        if (leftInfinite || rightInfinite)
        {
            return leftInfinite.CompareTo(rightInfinite);
        }

        string leftDigits = left.Coefficient.TrimStart('0');
        string rightDigits = right.Coefficient.TrimStart('0');
        int adjusted = (left.Exponent + leftDigits.Length).CompareTo(right.Exponent + rightDigits.Length);
        if (adjusted != 0)
        {
            return adjusted;
        }

        int width = Math.Max(leftDigits.Length, rightDigits.Length);
        return string.CompareOrdinal(leftDigits.PadRight(width, '0'), rightDigits.PadRight(width, '0'));
    }

    /// <summary><c>datetime.__lt__</c>: naive values by their fields, aware ones by their UTC instants, and a <c>TypeError</c> for one of each.</summary>
    private static int CompareDateTimes(PythonDateTime left, PythonDateTime right)
    {
        if (left.UtcOffset.HasValue != right.UtcOffset.HasValue)
        {
            throw new PythonException("TypeError", NaiveAwareMessage);
        }

        return UtcTicks(left).CompareTo(UtcTicks(right));
    }

    private static long UtcTicks(PythonDateTime value) => value.Value.Ticks - (value.UtcOffset ?? TimeSpan.Zero).Ticks;

    private static int CompareTimeDeltas(PythonTimeDelta left, PythonTimeDelta right) =>
        ((BigInteger)left.Days, left.Seconds, left.Microseconds).CompareTo(((BigInteger)right.Days, right.Seconds, right.Microseconds));
}
