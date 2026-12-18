using System.Globalization;

namespace Snip.Csvkit.In2csv.Json;

/// <summary>
/// CPython 3.14's <c>float.__repr__</c> (<c>Python/pystrtod.c</c>, <c>format_float_short</c> in mode <c>'r'</c>):
/// the shortest digits that read back as the same float, in fixed notation while the decimal point lies between
/// four places before the first digit and sixteen after it, otherwise as <c>d.ddde+XX</c>.
/// </summary>
internal static class PythonFloatRepr
{
    private const int LowestFixedPoint = -3;
    private const int HighestFixedPoint = 16;

    /// <summary><c>repr(value)</c>.</summary>
    /// <param name="value">The float.</param>
    /// <returns><c>nan</c>, <c>inf</c>, <c>-inf</c>, or the shortest round-trip digits as Python writes them.</returns>
    public static string Repr(double value)
    {
        if (double.IsNaN(value))
        {
            return "nan";
        }

        string sign = double.IsNegative(value) ? "-" : string.Empty;
        return double.IsInfinity(value) ? sign + "inf" : sign + FormatFinite(Math.Abs(value));
    }

    private static string FormatFinite(double magnitude)
    {
        (string digits, int point) = ShortestDigits(magnitude);
        return point is < LowestFixedPoint or > HighestFixedPoint
            ? FormatExponent(digits, point)
            : FormatFixed(digits, point);
    }

    /// <summary>The shortest round-trip digits without leading or trailing zeroes, and where the point falls among them.</summary>
    private static (string Digits, int Point) ShortestDigits(double magnitude)
    {
        string roundTrip = magnitude.ToString("R", CultureInfo.InvariantCulture);
        int exponentAt = roundTrip.IndexOf('E', StringComparison.Ordinal);
        string mantissa = exponentAt < 0 ? roundTrip : roundTrip[..exponentAt];
        int exponent = exponentAt < 0 ? 0 : int.Parse(roundTrip[(exponentAt + 1)..], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        int dot = mantissa.IndexOf('.', StringComparison.Ordinal);
        string allDigits = mantissa.Replace(".", string.Empty, StringComparison.Ordinal);
        int point = (dot < 0 ? mantissa.Length : dot) + exponent;
        string trimmedLeft = allDigits.TrimStart('0');
        point -= allDigits.Length - trimmedLeft.Length;
        string digits = trimmedLeft.TrimEnd('0');
        return digits.Length == 0 ? ("0", 1) : (digits, point);
    }

    private static string FormatExponent(string digits, int point)
    {
        string mantissa = digits.Length == 1 ? digits : digits[0] + "." + digits[1..];
        int exponent = point - 1;
        string exponentSign = exponent < 0 ? "-" : "+";
        return mantissa + "e" + exponentSign + Math.Abs(exponent).ToString("00", CultureInfo.InvariantCulture);
    }

    private static string FormatFixed(string digits, int point)
    {
        if (point <= 0)
        {
            return "0." + new string('0', -point) + digits;
        }

        return point >= digits.Length
            ? digits + new string('0', point - digits.Length) + ".0"
            : digits[..point] + "." + digits[point..];
    }
}
