using System.Globalization;
using System.Text;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Json.Writing;

/// <summary>
/// Writes a number as jq-1.8.2 does: a number read from JSON text keeps its canonical literal; a NaN
/// is <c>null</c>; an infinity is the largest double (<c>1.7976931348623157e+308</c>); any other double
/// takes its shortest round-trip digits, in exponent form (<c>1e+20</c>, <c>1e-05</c>) when the decimal
/// point falls more than 15 places past the digits or 4 or more places before them, as measured.
/// Built from the base class library and the measured output, not from jq's bundled <c>dtoa.c</c>.
/// </summary>
public static class JqNumberText
{
    private const string LargestDouble = "1.7976931348623157e+308";

    /// <summary>Gives the text jq writes for <paramref name="number"/>, with NaN written as <c>null</c>.</summary>
    /// <param name="number">The number.</param>
    /// <returns>The number's text.</returns>
    public static string Format(JqNumber number)
    {
        ArgumentNullException.ThrowIfNull(number);
        return number.Literal ?? FormatDouble(number.Value);
    }

    /// <summary>Gives the text jq writes for a computed double.</summary>
    /// <param name="value">The double.</param>
    /// <returns>The double's text.</returns>
    public static string FormatDouble(double value)
    {
        if (double.IsNaN(value))
        {
            return "null";
        }

        string sign = double.IsNegative(value) ? "-" : string.Empty;
        if (double.IsInfinity(value))
        {
            return sign + LargestDouble;
        }

        return value == 0 ? sign + "0" : sign + FormatFinite(Math.Abs(value));
    }

    private static string FormatFinite(double magnitude)
    {
        string roundTrip = magnitude.ToString("R", CultureInfo.InvariantCulture);
        int exponentIndex = roundTrip.IndexOf('E', StringComparison.Ordinal);
        string mantissa = exponentIndex < 0 ? roundTrip : roundTrip[..exponentIndex];
        int exponent = exponentIndex < 0 ? 0 : int.Parse(roundTrip[(exponentIndex + 1)..], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        int point = mantissa.IndexOf('.', StringComparison.Ordinal);
        string allDigits = mantissa.Replace(".", string.Empty, StringComparison.Ordinal);
        int decimalPoint = (point < 0 ? mantissa.Length : point) + exponent;
        string significant = allDigits.TrimStart('0');
        decimalPoint -= allDigits.Length - significant.Length;
        string digits = significant.TrimEnd('0');
        return Layout(digits, decimalPoint);
    }

    private static string Layout(string digits, int decimalPoint)
    {
        if (decimalPoint <= -4 || decimalPoint > digits.Length + 15)
        {
            return Exponential(digits, decimalPoint - 1);
        }

        if (decimalPoint <= 0)
        {
            return "0." + new string('0', -decimalPoint) + digits;
        }

        return decimalPoint >= digits.Length
            ? digits + new string('0', decimalPoint - digits.Length)
            : digits[..decimalPoint] + "." + digits[decimalPoint..];
    }

    private static string Exponential(string digits, int exponent)
    {
        StringBuilder text = new();
        text.Append(digits[0]);
        if (digits.Length > 1)
        {
            text.Append('.').Append(digits, 1, digits.Length - 1);
        }

        text.Append('e').Append(exponent < 0 ? '-' : '+');
        text.Append(Math.Abs(exponent).ToString("00", CultureInfo.InvariantCulture));
        return text.ToString();
    }
}
