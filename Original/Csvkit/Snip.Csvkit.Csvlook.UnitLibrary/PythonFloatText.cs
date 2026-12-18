using System.Globalization;

namespace Snip.Csvkit.Csvlook;

/// <summary>
/// CPython 3.14's <c>repr(float)</c> (<c>Objects/floatobject.c</c>, <c>float_repr</c>), which agate's
/// <c>Number.cast</c> (<c>Decimal(repr(d))</c>) and <c>Text.cast</c> (<c>str(d)</c>) apply to a float a
/// <c>-u 2</c> reader returns. The same translation as <c>Snip.Csvkit.Agate.Csv.PythonFloat.Repr</c>, which
/// that library keeps internal.
/// </summary>
internal static class PythonFloatText
{
    /// <summary>
    /// Formats <paramref name="value"/> as <c>repr(value)</c> does: the shortest digits that read back to the
    /// same value, positional from 1e-4 up to 1e16 with at least one digit after the point, and in exponent
    /// form (<c>1e+16</c>, <c>1.5e-05</c>) outside that range.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <returns>Python's text for the value.</returns>
    public static string Repr(double value)
    {
        if (!double.IsFinite(value))
        {
            return NonFinite(value);
        }

        string sign = double.IsNegative(value) ? "-" : string.Empty;
        return sign + (value == 0 ? "0.0" : Finite(Math.Abs(value)));
    }

    private static string NonFinite(double value) => double.IsNaN(value) ? "nan" : value > 0 ? "inf" : "-inf";

    private static string Finite(double magnitude)
    {
        (string digits, int exponent) = ShortestDigits(magnitude);
        return exponent is >= -4 and < 16 ? Positional(digits, exponent) : Scientific(digits, exponent);
    }

    private static (string Digits, int Exponent) ShortestDigits(double magnitude)
    {
        string roundTrip = magnitude.ToString("R", CultureInfo.InvariantCulture);
        int exponentAt = roundTrip.IndexOf('E', StringComparison.Ordinal);
        int exponent = exponentAt < 0 ? 0 : int.Parse(roundTrip[(exponentAt + 1)..], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        string mantissa = exponentAt < 0 ? roundTrip : roundTrip[..exponentAt];
        int point = mantissa.IndexOf('.', StringComparison.Ordinal);
        string integerPart = point < 0 ? mantissa : mantissa[..point];
        string allDigits = integerPart + (point < 0 ? string.Empty : mantissa[(point + 1)..]);
        string significant = allDigits.TrimStart('0');
        int leadingZeros = allDigits.Length - significant.Length;
        return (significant.TrimEnd('0'), integerPart.Length - 1 - leadingZeros + exponent);
    }

    private static string Positional(string digits, int exponent)
    {
        if (exponent < 0)
        {
            return "0." + new string('0', -exponent - 1) + digits;
        }

        string integerPart = digits.Length > exponent ? digits[..(exponent + 1)] : digits.PadRight(exponent + 1, '0');
        string fraction = digits.Length > exponent + 1 ? digits[(exponent + 1)..] : "0";
        return integerPart + "." + fraction;
    }

    private static string Scientific(string digits, int exponent)
    {
        string mantissa = digits.Length == 1 ? digits : digits[..1] + "." + digits[1..];
        string exponentSign = exponent < 0 ? "-" : "+";
        return mantissa + "e" + exponentSign + Math.Abs(exponent).ToString("00", CultureInfo.InvariantCulture);
    }
}
