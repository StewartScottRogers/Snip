using System.Globalization;
using System.Numerics;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Types.TimeParse;

/// <summary>
/// The <c>try</c> block of pytimeparse 1.1.10's <c>timeparse</c> (timeparse.py lines 174 to 217): turns the
/// matched fields into seconds with <c>MULTIPLIERS</c>, as an <c>int</c> when every field is digits, an
/// <c>int</c> summed exactly in <c>Decimal</c> when only the seconds are digits or absent, and a <c>float</c>
/// otherwise. <see langword="null"/> stands for the <c>ValueError</c> or <c>InvalidOperation</c> that sends
/// <c>timeparse</c> on to its next time format.
/// </summary>
internal static class PyTimeParseSums
{
    /// <summary><c>MULTIPLIERS</c>, timeparse.py lines 83 to 93, in the order of the fields.</summary>
    private static readonly int[] Multipliers = [60 * 60 * 24 * 7, 60 * 60 * 24, 60 * 60, 60, 1];

    /// <summary>The index of <c>secs</c> in the fields and <see cref="Multipliers"/>.</summary>
    private const int SecsIndex = 4;

    /// <summary>
    /// CPython 3.14's default <c>sys.get_int_max_str_digits()</c>: <c>int(v, 10)</c> raises <c>ValueError</c>
    /// for a string of more digits.
    /// </summary>
    private const int IntMaxStrDigits = 4300;

    /// <summary>Ports timeparse.py lines 174 to 217.</summary>
    /// <param name="sign">-1 or 1, from the sign before the expression.</param>
    /// <param name="mdict">The fields <c>weeks</c>, <c>days</c>, <c>hours</c>, <c>mins</c> and <c>secs</c>; <see langword="null"/> where unmatched.</param>
    /// <returns>The seconds, or <see langword="null"/> when a field does not convert.</returns>
    public static PyTimeParseSeconds? Sum(int sign, string?[] mdict)
    {
        if (mdict.All(v => v is null || IsDigit(v)))
        {
            return SumIntegers(sign, mdict);
        }

        string? secs = mdict[SecsIndex];
        return secs is null || IsDigit(secs) ? SumDecimalsAndIntegerSeconds(sign, mdict, secs) : SumFloats(sign, mdict);
    }

    /// <summary>
    /// Ports lines 176 to 183: <c>sign * sum([MULTIPLIERS[k] * int(v, 10) ...])</c>.
    /// </summary>
    private static PyTimeParseSeconds? SumIntegers(int sign, string?[] mdict)
    {
        BigInteger total = BigInteger.Zero;
        for (int k = 0; k < mdict.Length; k++)
        {
            if (mdict[k] is string v)
            {
                if (ParseInt(v) is not BigInteger value)
                {
                    return null;
                }

                total += Multipliers[k] * value;
            }
        }

        return PyTimeParseSeconds.FromInteger(sign * total);
    }

    /// <summary>
    /// Ports lines 185 to 204: <c>sign * (int(sum([MULTIPLIERS[k] * Decimal(v) ...if k != "secs"...])) +
    /// (int(mdict["secs"], 10) if mdict["secs"] else 0))</c>, each product and partial sum held to the default
    /// decimal context's 28 digits.
    /// </summary>
    private static PyTimeParseSeconds? SumDecimalsAndIntegerSeconds(int sign, string?[] mdict, string? secs)
    {
        if (DecimalTerms(mdict) is not List<PythonDecimal> terms)
        {
            return null;
        }

        BigInteger whole = ToInteger(terms.Aggregate(new PythonDecimal(false, "0", BigInteger.Zero, PythonDecimalKind.Finite), Add));
        BigInteger? seconds = secs is null ? BigInteger.Zero : ParseInt(secs);
        return seconds is BigInteger integerSeconds ? PyTimeParseSeconds.FromInteger(sign * (whole + integerSeconds)) : null;
    }

    /// <summary>
    /// The list of line 197: <c>[MULTIPLIERS[k] * Decimal(v) for (k, v) in mdict.items() if k != "secs" and v is
    /// not None]</c>, or <see langword="null"/> for the <c>InvalidOperation</c> of a field <c>Decimal</c> refuses.
    /// </summary>
    private static List<PythonDecimal>? DecimalTerms(string?[] mdict)
    {
        List<PythonDecimal> terms = [];
        for (int k = 0; k < SecsIndex; k++)
        {
            if (mdict[k] is string v)
            {
                if (PythonDecimal.TryParse(v) is not PythonDecimal value)
                {
                    return null;
                }

                terms.Add(Multiply(Multipliers[k], value));
            }
        }

        return terms;
    }

    /// <summary>
    /// Ports lines 205 to 213: <c>sign * sum([MULTIPLIERS[k] * float(v) ...])</c>.
    /// </summary>
    private static PyTimeParseSeconds? SumFloats(int sign, string?[] mdict)
    {
        List<double> terms = [];
        for (int k = 0; k < mdict.Length; k++)
        {
            if (mdict[k] is string v)
            {
                if (ParseFloat(v) is not double value)
                {
                    return null;
                }

                terms.Add(Multipliers[k] * value);
            }
        }

        return PyTimeParseSeconds.FromFloat(sign * SumFloatsCompensated(terms));
    }

    /// <summary>
    /// Ports CPython 3.14's <c>sum()</c> of floats (<c>builtin_sum_impl</c>, <c>Python/bltinmodule.c</c>):
    /// the int start 0 plus the first float gives that float, and the rest are added with Neumaier's compensated
    /// summation, the compensation added at the end only when it is non-zero and finite.
    /// </summary>
    /// <param name="items">The floats; at least one.</param>
    /// <returns>The sum.</returns>
    internal static double SumFloatsCompensated(IReadOnlyList<double> items)
    {
        double fResult = items[0];
        double c = 0.0;
        for (int i = 1; i < items.Count; i++)
        {
            double x = items[i];
            double t = fResult + x;
            c += Math.Abs(fResult) >= Math.Abs(x) ? (fResult - t) + x : (x - t) + fResult;
            fResult = t;
        }

        return c != 0.0 && double.IsFinite(c) ? fResult + c : fResult;
    }

    /// <summary><c>str.isdigit()</c> on a field the patterns matched, whose digits are already ASCII.</summary>
    private static bool IsDigit(string v) => v.All(char.IsAsciiDigit);

    /// <summary>
    /// <c>int(v, 10)</c> on a field of ASCII digits: <see langword="null"/> for the <c>ValueError</c> CPython
    /// raises past <see cref="IntMaxStrDigits"/> digits.
    /// </summary>
    private static BigInteger? ParseInt(string v) =>
        v.Length > IntMaxStrDigits ? null : BigInteger.Parse(v, NumberStyles.None, CultureInfo.InvariantCulture);

    /// <summary>
    /// <c>float(v)</c> on a field of ASCII digits and points: <see langword="null"/> for the <c>ValueError</c> of
    /// a field with no digit or more than one point.
    /// </summary>
    private static double? ParseFloat(string v) =>
        v.AsSpan().Count('.') > 1 || !v.AsSpan().ContainsAnyInRange('0', '9')
            ? null
            : double.Parse(v, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);

    /// <summary>
    /// <c>int * Decimal</c>: the exact product, then <c>_fix</c> in the default context. A multiplicand whose
    /// adjusted exponent already passes <c>Emax</c> overflows whatever positive int multiplies it, so <c>_fix</c>
    /// raises <c>decimal.Overflow</c> on it first, sparing the product of its million digits.
    /// </summary>
    private static PythonDecimal Multiply(int multiplier, PythonDecimal value)
    {
        PythonDecimal multiplicand = value.Coefficient.Length + value.Exponent - 1 > PythonDecimalContext.Emax
            ? PythonDecimalContext.Fix(value)
            : value;
        return Finite(BigInteger.Parse(multiplicand.Coefficient, CultureInfo.InvariantCulture) * multiplier, multiplicand.Exponent);
    }

    /// <summary><c>Decimal + Decimal</c> of two non-negative decimals: the exact sum, then <c>_fix</c>.</summary>
    private static PythonDecimal Add(PythonDecimal left, PythonDecimal right)
    {
        BigInteger exponent = BigInteger.Min(left.Exponent, right.Exponent);
        return Finite(Scale(left, exponent) + Scale(right, exponent), exponent);
    }

    /// <summary>The coefficient of <paramref name="value"/> written over <paramref name="exponent"/>, no larger than its own.</summary>
    private static BigInteger Scale(PythonDecimal value, BigInteger exponent) =>
        BigInteger.Parse(value.Coefficient, CultureInfo.InvariantCulture) * BigInteger.Pow(10, (int)(value.Exponent - exponent));

    /// <summary>A non-negative finite decimal from an exact coefficient and exponent, held in the default context.</summary>
    private static PythonDecimal Finite(BigInteger coefficient, BigInteger exponent) =>
        PythonDecimalContext.Fix(new PythonDecimal(false, coefficient.ToString(CultureInfo.InvariantCulture), exponent, PythonDecimalKind.Finite));

    /// <summary><c>int(Decimal)</c>: the value truncated toward zero.</summary>
    private static BigInteger ToInteger(PythonDecimal value)
    {
        BigInteger coefficient = BigInteger.Parse(value.Coefficient, CultureInfo.InvariantCulture);
        return value.Exponent.Sign >= 0
            ? coefficient * BigInteger.Pow(10, (int)value.Exponent)
            : coefficient / BigInteger.Pow(10, (int)-value.Exponent);
    }
}
