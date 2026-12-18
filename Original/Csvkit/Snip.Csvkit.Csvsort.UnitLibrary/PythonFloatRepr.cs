using System.Globalization;

namespace Snip.Csvkit.Csvsort;

/// <summary>
/// CPython's <c>repr(float)</c> (<c>Python/pystrtod.c</c>, <c>PyOS_double_to_string</c> with <c>'r'</c>): the
/// shortest digits that read back to the value, positional when the decimal point falls within 16 digits of
/// the first digit and no more than 4 places before it, otherwise <c>d.ddde+XX</c>.
/// </summary>
internal static class PythonFloatRepr
{
    /// <summary>Formats <paramref name="value"/> as <c>repr</c> does.</summary>
    /// <param name="value">The value.</param>
    /// <returns><c>inf</c>, <c>-inf</c>, <c>nan</c>, <c>1.5</c>, <c>1e+16</c>, <c>1e-05</c> and so on.</returns>
    public static string Format(double value)
    {
        if (!double.IsFinite(value))
        {
            return NonFinite(value);
        }

        string sign = double.IsNegative(value) ? "-" : string.Empty;
        return sign + (value == 0 ? "0.0" : Magnitude(Math.Abs(value)));
    }

    private static string NonFinite(double value) => double.IsNaN(value) ? "nan" : value > 0 ? "inf" : "-inf";

    private static string Magnitude(double magnitude)
    {
        (string digits, int pointPosition) = ShortestDigits(magnitude);
        return pointPosition is <= -4 or > 16 ? Exponential(digits, pointPosition) : Positional(digits, pointPosition);
    }

    /// <summary>The shortest round-trip digits, without leading or trailing zeros, and where the point falls: the value is <c>0.digits * 10**position</c>.</summary>
    private static (string Digits, int PointPosition) ShortestDigits(double magnitude)
    {
        string text = magnitude.ToString("R", CultureInfo.InvariantCulture);
        int exponentAt = text.IndexOf('E', StringComparison.Ordinal);
        int exponent = exponentAt < 0 ? 0 : int.Parse(text[(exponentAt + 1)..], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        string mantissa = exponentAt < 0 ? text : text[..exponentAt];
        int point = mantissa.IndexOf('.', StringComparison.Ordinal);
        string integerPart = point < 0 ? mantissa : mantissa[..point];
        string digits = mantissa.Replace(".", string.Empty, StringComparison.Ordinal);
        string trimmed = digits.TrimStart('0');
        int position = integerPart.Length + exponent - (digits.Length - trimmed.Length);
        return (trimmed.TrimEnd('0'), position);
    }

    private static string Positional(string digits, int pointPosition)
    {
        if (pointPosition <= 0)
        {
            return "0." + new string('0', -pointPosition) + digits;
        }

        return pointPosition >= digits.Length
            ? digits + new string('0', pointPosition - digits.Length) + ".0"
            : digits[..pointPosition] + "." + digits[pointPosition..];
    }

    private static string Exponential(string digits, int pointPosition)
    {
        int exponent = pointPosition - 1;
        string mantissa = digits.Length == 1 ? digits : digits[..1] + "." + digits[1..];
        string sign = exponent < 0 ? "-" : "+";
        return mantissa + "e" + sign + Math.Abs(exponent).ToString("D2", CultureInfo.InvariantCulture);
    }
}
