using System.Globalization;
using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Table;

/// <summary>
/// How agate 1.14.2's <c>print_table</c> writes a <c>Number</c>: <c>utils.max_precision</c> (agate/utils.py
/// lines 119-151) counts a column's decimal places, and Babel 2.17.0's <c>format_decimal</c>
/// (babel/numbers.py lines 525-580, <c>NumberPattern.apply</c> lines 1377-1474, <c>_format_int</c>,
/// <c>_quantize_value</c> and <c>_format_frac</c> lines 1533-1592) writes each value with the pattern
/// <c>utils.make_number_formatter</c> (lines 154-166) makes: <c>#,##0.</c>, that many zeros and the
/// ellipsis, then the same after <c>;-</c>. The locale's symbols are <c>en_US</c>'s: <c>,</c> groups and
/// <c>.</c> is the point.
/// </summary>
public static class AgateNumberFormat
{
    /// <summary>The <c>decimal</c> module's default context precision (<c>getcontext().prec</c>).</summary>
    private const int ContextPrecision = 28;

    /// <summary>
    /// Ports <c>utils.max_precision</c>: the most decimal places of any value after <c>normalize()</c>, skipping
    /// <c>None</c>, NaN and infinities, cut so whole and decimal places together fit the context precision.
    /// </summary>
    /// <param name="values">The column's values.</param>
    /// <returns>The decimal places, which the cut can make negative.</returns>
    public static long MaxPrecision(IEnumerable<object?> values)
    {
        BigInteger maxWholePlaces = BigInteger.One;
        BigInteger maxDecimalPlaces = BigInteger.Zero;
        foreach (PythonDecimal value in values.OfType<PythonDecimal>().Where(value => value.Kind == PythonDecimalKind.Finite))
        {
            (string digits, BigInteger exponent) = Normalize(value);
            BigInteger exponentPlaces = -exponent;
            maxWholePlaces = BigInteger.Max(maxWholePlaces, digits.Length - exponentPlaces);
            maxDecimalPlaces = BigInteger.Max(maxDecimalPlaces, exponentPlaces);
        }

        if (maxWholePlaces + maxDecimalPlaces > ContextPrecision)
        {
            maxDecimalPlaces = ContextPrecision - maxWholePlaces;
        }

        return (long)BigInteger.Clamp(maxDecimalPlaces, long.MinValue, long.MaxValue);
    }

    /// <summary>
    /// Ports <c>format_decimal(value, format=make_number_formatter(decimalPlaces, ...), locale='en_US')</c>: the
    /// sign's prefix, the value's absolute quantized to <paramref name="decimalPlaces"/> places with its integer
    /// part grouped in threes, then <paramref name="suffix"/>.
    /// </summary>
    /// <param name="value">A finite value or a NaN; <c>print_table</c> writes an infinity with <c>str</c> instead.</param>
    /// <param name="decimalPlaces">The pattern's decimal places; a negative count gives no zeros.</param>
    /// <param name="suffix">The ellipsis the pattern ends with, or an empty string.</param>
    /// <returns>The formatted number.</returns>
    /// <exception cref="ArgumentException">The value is an infinity.</exception>
    /// <exception cref="PythonException">
    /// <c>decimal.InvalidOperation</c> when the quantized value needs more than 28 digits, or <c>IndexError</c>
    /// when <paramref name="decimalPlaces"/> is negative (<c>_format_frac</c> strips its last zero, then reads past it).
    /// </exception>
    public static string FormatDecimal(PythonDecimal value, long decimalPlaces, string suffix)
    {
        if (value.Kind == PythonDecimalKind.Infinity)
        {
            throw new ArgumentException("print_table writes an infinity with str(), not format_decimal.", nameof(value));
        }

        string sign = value.IsNegative ? "-" : string.Empty;
        string fixedPoint = value.Kind == PythonDecimalKind.Finite
            ? QuantizedFixedPoint(value, -Math.Max(decimalPlaces, 0))
            : sign + "NaN" + value.Coefficient;
        return sign + FormatFixedPoint(fixedPoint, decimalPlaces) + suffix;
    }

    /// <summary><c>a, sep, b = fixed_point.partition('.')</c>, then the grouped <c>a</c> and <c>_format_frac(b or '0')</c>.</summary>
    private static string FormatFixedPoint(string fixedPoint, long decimalPlaces)
    {
        int point = fixedPoint.IndexOf('.', StringComparison.Ordinal);
        return point < 0
            ? GroupInteger(fixedPoint) + FormatFraction("0", decimalPlaces)
            : GroupInteger(fixedPoint[..point]) + FormatFraction(fixedPoint[(point + 1)..], decimalPlaces);
    }

    /// <summary><c>Decimal.normalize()</c>'s coefficient and exponent: trailing zeros stripped, zero at exponent 0.</summary>
    private static (string Digits, BigInteger Exponent) Normalize(PythonDecimal value)
    {
        if (value.Coefficient == "0")
        {
            return ("0", BigInteger.Zero);
        }

        string digits = value.Coefficient.TrimEnd('0');
        return (digits, value.Exponent + (value.Coefficient.Length - digits.Length));
    }

    /// <summary>
    /// <c>abs(value).quantize(Decimal(10) ** -places)</c> (ROUND_HALF_EVEN) written with <c>'{:f}'</c>; more than 28
    /// digits raise <c>InvalidOperation</c>.
    /// </summary>
    private static string QuantizedFixedPoint(PythonDecimal value, long exponent)
    {
        BigInteger coefficient = Rescale(BigInteger.Parse(value.Coefficient, CultureInfo.InvariantCulture), value.Exponent, exponent);
        string digits = coefficient.ToString(CultureInfo.InvariantCulture);
        if (digits.Length > ContextPrecision)
        {
            throw new PythonException("decimal.InvalidOperation", "[<class 'decimal.InvalidOperation'>]");
        }

        if (exponent == 0)
        {
            return digits;
        }

        int places = (int)-exponent;
        string padded = digits.PadLeft(places + 1, '0');
        return padded[..^places] + "." + padded[^places..];
    }

    private static BigInteger Rescale(BigInteger coefficient, BigInteger exponent, BigInteger target)
    {
        if (exponent >= target)
        {
            return coefficient * BigInteger.Pow(10, (int)BigInteger.Min(exponent - target, ContextPrecision + 1));
        }

        BigInteger divisor = BigInteger.Pow(10, (int)BigInteger.Min(target - exponent, ContextPrecision + 2));
        BigInteger quotient = BigInteger.DivRem(coefficient, divisor, out BigInteger remainder);
        int half = (remainder * 2).CompareTo(divisor);
        return half > 0 || (half == 0 && !quotient.IsEven) ? quotient + 1 : quotient;
    }

    /// <summary><c>_format_int(a, 1, 4)</c> with grouping (3, 3) and <c>en_US</c>'s group symbol <c>,</c>.</summary>
    private static string GroupInteger(string value)
    {
        string grouped = string.Empty;
        while (value.Length > 3)
        {
            grouped = "," + value[^3..] + grouped;
            value = value[..^3];
        }

        return value + grouped;
    }

    /// <summary>
    /// <c>_format_frac(value, force_frac=(places, places))</c> with <c>en_US</c>'s decimal symbol <c>.</c>. The
    /// value is <c>0</c> (from <c>b or '0'</c>) or has exactly <paramref name="places"/> digits, so: padded with
    /// zeros to the places; nothing for no places; and for negative places, the loop that strips trailing zeros
    /// while <c>len(value) &gt; min</c> empties <c>'0'</c> and then reads <c>value[-1]</c> of an empty string.
    /// </summary>
    private static string FormatFraction(string value, long places)
    {
        if (places < 0)
        {
            throw new PythonException("IndexError", "string index out of range");
        }

        return places == 0 ? string.Empty : "." + value.PadRight((int)places, '0');
    }
}
