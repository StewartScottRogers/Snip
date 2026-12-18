using System.Globalization;
using System.Numerics;
using System.Text;

namespace Snip.Csvkit.Csvstat.Formatting;

/// <summary>
/// CPython 3.14's <c>PyOS_double_to_string</c> (<c>Python/pystrtod.c</c>, <c>format_float_short</c>) for the
/// <c>%e</c>, <c>%f</c> and <c>%g</c> conversions: the binary value's exact decimal expansion rounded half to even
/// (what <c>_Py_dg_dtoa</c> gives), laid out as the C code lays out its digits. The value is never a NaN.
/// </summary>
internal static class PythonFloatFormat
{
    /// <summary>Formats <paramref name="value"/> as <c>PyOS_double_to_string(value, type, precision, flags)</c>.</summary>
    /// <param name="value">The value, finite or infinite.</param>
    /// <param name="type">One of <c>e E f F g G</c>.</param>
    /// <param name="precision">The precision, at least 0.</param>
    /// <param name="alternate">Whether <c>#</c> (<c>Py_DTSF_ALT</c>) was given.</param>
    /// <returns>The text, with a <c>-</c> for a negative value.</returns>
    public static string Format(double value, char type, int precision, bool alternate)
    {
        bool upper = char.IsUpper(type);
        string sign = double.IsNegative(value) ? "-" : string.Empty;
        if (double.IsInfinity(value))
        {
            return sign + (upper ? "INF" : "inf");
        }

        (BigInteger numerator, BigInteger denominator) = Exact(Math.Abs(value));
        string body = char.ToLowerInvariant(type) switch
        {
            'f' => Fixed(numerator, denominator, precision, alternate),
            'e' => Exponent(numerator, denominator, precision, alternate, upper),
            _ => General(numerator, denominator, Math.Max(precision, 1), alternate, upper),
        };
        return sign + body;
    }

    /// <summary>
    /// <c>repr(value)</c> of a finite value: <c>format_float_short</c> in mode 0 (the shortest digits that read back to
    /// the value, which .NET's <c>"R"</c> gives), positional when the point is at -4 to 16 with <c>.0</c> added to a
    /// whole number, otherwise <c>d.ddde+XX</c>.
    /// </summary>
    /// <param name="value">The value, finite.</param>
    /// <returns>Python's text for the value.</returns>
    public static string Repr(double value)
    {
        string sign = double.IsNegative(value) ? "-" : string.Empty;
        if (value == 0)
        {
            return sign + "0.0";
        }

        (string digits, int firstDigitExponent) = ShortestDigits(Math.Abs(value));
        return sign + ReprLayout(digits, firstDigitExponent);
    }

    /// <summary>The shortest round-trip digits of a positive value, without zeroes either side, and the decimal exponent of the first.</summary>
    private static (string Digits, int Exponent) ShortestDigits(double magnitude)
    {
        string[] parts = magnitude.ToString("R", CultureInfo.InvariantCulture).Split('E');
        int exponent = parts.Length == 1 ? 0 : int.Parse(parts[1], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        string[] mantissa = parts[0].Split('.');
        string allDigits = mantissa[0] + (mantissa.Length == 1 ? string.Empty : mantissa[1]);
        string significant = allDigits.TrimStart('0');
        return (significant.TrimEnd('0'), mantissa[0].Length - 1 - (allDigits.Length - significant.Length) + exponent);
    }

    /// <summary><c>repr</c>'s layout of nonzero digits: exponent form below 1e-4 or from 1e16, else positional with at least <c>.0</c>.</summary>
    private static string ReprLayout(string digits, int firstDigitExponent)
    {
        if (firstDigitExponent is < -4 or >= 16)
        {
            string scientific = digits.Length == 1 ? digits : digits[..1] + "." + digits[1..];
            return scientific + ExponentText(firstDigitExponent, upper: false);
        }

        string positional = Layout(digits, firstDigitExponent + 1, digits.Length, alternate: false);
        return positional.Contains('.', StringComparison.Ordinal) ? positional : positional + ".0";
    }

    /// <summary><c>'f'</c> (mode 3): rounded to <paramref name="precision"/> places after the point.</summary>
    private static string Fixed(BigInteger numerator, BigInteger denominator, int precision, bool alternate)
    {
        string digits = RoundHalfEven(numerator * BigInteger.Pow(10, precision), denominator).ToString(CultureInfo.InvariantCulture).PadLeft(precision + 1, '0');
        string whole = digits[..^precision];
        return precision > 0 ? whole + "." + digits[^precision..] : whole + (alternate ? "." : string.Empty);
    }

    /// <summary><c>'e'</c> (mode 2, <c>precision + 1</c> digits): one digit, the point, the rest and the exponent.</summary>
    private static string Exponent(BigInteger numerator, BigInteger denominator, int precision, bool alternate, bool upper)
    {
        (BigInteger significand, int exponent) = Significant(numerator, denominator, precision + 1);
        string digits = significand.ToString(CultureInfo.InvariantCulture);
        return Layout(digits, 1, precision + 1, alternate) + ExponentText(exponent, upper);
    }

    /// <summary>
    /// <c>'g'</c> (mode 2, <paramref name="precision"/> digits, trailing zeroes dropped unless <c>#</c>): exponent form
    /// when the point would sit at or before the fourth place after it, or past the digits.
    /// </summary>
    private static string General(BigInteger numerator, BigInteger denominator, int precision, bool alternate, bool upper)
    {
        (BigInteger significand, int exponent) = Significant(numerator, denominator, precision);
        string digits = significand.IsZero ? "0" : significand.ToString(CultureInfo.InvariantCulture).TrimEnd('0');
        int pointPosition = exponent + 1;
        int digitsEnd = alternate ? precision : digits.Length;
        return pointPosition <= -4 || pointPosition > precision
            ? Layout(digits, 1, digitsEnd, alternate) + ExponentText(exponent, upper)
            : Layout(digits, pointPosition, digitsEnd, alternate);
    }

    /// <summary>
    /// <c>format_float_short</c>'s layout of the slice <c>vdigits[vdigits_start:vdigits_end]</c> of the digits padded
    /// with zeroes both ways, with the point at <paramref name="pointPosition"/>; a trailing point is dropped unless <c>#</c>.
    /// </summary>
    private static string Layout(string digits, int pointPosition, int digitsEnd, bool alternate)
    {
        int end = Math.Max(digitsEnd, pointPosition);
        StringBuilder text = new();
        if (pointPosition <= 0)
        {
            text.Append("0.").Append('0', -pointPosition).Append(digits);
        }
        else if (pointPosition <= digits.Length)
        {
            text.Append(digits, 0, pointPosition).Append('.').Append(digits, pointPosition, digits.Length - pointPosition);
        }
        else
        {
            text.Append(digits).Append('0', pointPosition - digits.Length).Append('.');
        }

        text.Append('0', end - Math.Max(digits.Length, pointPosition));
        if (text[^1] == '.' && !alternate)
        {
            text.Length--;
        }

        return text.ToString();
    }

    /// <summary><c>"%+.02d"</c> after <c>e</c> or <c>E</c>.</summary>
    private static string ExponentText(int exponent, bool upper) =>
        (upper ? "E" : "e") + (exponent < 0 ? "-" : "+") + Math.Abs(exponent).ToString("00", CultureInfo.InvariantCulture);

    /// <summary>
    /// The value rounded half to even to <paramref name="digitCount"/> significant digits, and the decimal exponent of
    /// its first digit; zero is <c>0</c> at exponent 0.
    /// </summary>
    private static (BigInteger Significand, int Exponent) Significant(BigInteger numerator, BigInteger denominator, int digitCount)
    {
        if (numerator.IsZero)
        {
            return (BigInteger.Zero, 0);
        }

        int exponent = DecimalExponent(numerator, denominator);
        int scale = digitCount - 1 - exponent;
        BigInteger significand = scale >= 0
            ? RoundHalfEven(numerator * BigInteger.Pow(10, scale), denominator)
            : RoundHalfEven(numerator, denominator * BigInteger.Pow(10, -scale));
        if (significand == BigInteger.Pow(10, digitCount))
        {
            significand /= 10;
            exponent++;
        }

        return (significand, exponent);
    }

    /// <summary>
    /// <c>floor(log10(numerator / denominator))</c> for a positive value: one less than the digits of the whole part
    /// at or above 1; below 1, minus the digits of <c>denominator // numerator</c> (never an exact power of ten, since
    /// a binary fraction is never one).
    /// </summary>
    private static int DecimalExponent(BigInteger numerator, BigInteger denominator)
    {
        BigInteger whole = numerator / denominator;
        return whole.IsZero
            ? -(denominator / numerator).ToString(CultureInfo.InvariantCulture).Length
            : whole.ToString(CultureInfo.InvariantCulture).Length - 1;
    }

    private static BigInteger RoundHalfEven(BigInteger numerator, BigInteger denominator)
    {
        BigInteger quotient = BigInteger.DivRem(numerator, denominator, out BigInteger remainder);
        int half = (remainder * 2).CompareTo(denominator);
        return half > 0 || (half == 0 && !quotient.IsEven) ? quotient + 1 : quotient;
    }

    /// <summary>The non-negative finite double as an exact fraction: mantissa times a power of two.</summary>
    private static (BigInteger Numerator, BigInteger Denominator) Exact(double magnitude)
    {
        long bits = BitConverter.DoubleToInt64Bits(magnitude);
        int biasedExponent = (int)(bits >> 52);
        long mantissa = bits & 0xFFFFFFFFFFFFFL;
        if (biasedExponent == 0)
        {
            biasedExponent = 1;
        }
        else
        {
            mantissa |= 1L << 52;
        }

        int exponent = biasedExponent - 1075;
        return exponent >= 0 ? (new BigInteger(mantissa) << exponent, BigInteger.One) : (new BigInteger(mantissa), BigInteger.One << -exponent);
    }
}
