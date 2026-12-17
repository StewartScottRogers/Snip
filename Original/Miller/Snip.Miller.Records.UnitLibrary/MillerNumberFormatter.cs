using System.Globalization;
using System.Text;

namespace Snip.Miller.Records;

/// <summary>
/// Formats a computed number as mlr 6.24.0 prints it: an int in decimal, a float as the
/// shortest digits that read back to the same double, written out in full without an exponent
/// (Go's <c>strconv.FormatFloat(f, 'f', -1, 64)</c>), with <c>+Inf</c>, <c>-Inf</c> and <c>NaN</c>.
/// </summary>
public static class MillerNumberFormatter
{
    /// <summary>Formats an int in decimal: <c>-16</c>, <c>4611686018427387904</c>.</summary>
    /// <param name="value">The int to format.</param>
    /// <returns>The decimal digits, with a leading <c>-</c> when negative.</returns>
    public static string FormatInt(long value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Formats a float as Miller prints a computed one: <c>0.3333333333333333</c>,
    /// <c>18446744073709552000</c>, <c>3</c>, <c>0.0000001</c>, <c>-0</c>.
    /// </summary>
    /// <param name="value">The float to format.</param>
    /// <returns>The shortest round-trip digits in fixed notation.</returns>
    public static string FormatFloat(double value)
    {
        if (double.IsNaN(value))
        {
            return "NaN";
        }

        if (double.IsInfinity(value))
        {
            return value > 0 ? "+Inf" : "-Inf";
        }

        string fixedNotation = FormatFiniteMagnitude(Math.Abs(value));
        return double.IsNegative(value) ? "-" + fixedNotation : fixedNotation;
    }

    private static string FormatFiniteMagnitude(double magnitude)
    {
        string shortest = magnitude.ToString("R", CultureInfo.InvariantCulture);
        int exponentAt = shortest.IndexOf('E', StringComparison.Ordinal);
        int exponent = exponentAt < 0 ? 0 : int.Parse(shortest[(exponentAt + 1)..], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        string mantissa = exponentAt < 0 ? shortest : shortest[..exponentAt];
        int pointAt = mantissa.IndexOf('.', StringComparison.Ordinal);
        int integerDigits = pointAt < 0 ? mantissa.Length : pointAt;
        string digits = mantissa.Replace(".", string.Empty, StringComparison.Ordinal);
        return WriteFixed(digits, integerDigits + exponent);
    }

    private static string WriteFixed(string digits, int pointPosition)
    {
        string significant = digits.TrimStart('0');
        pointPosition -= digits.Length - significant.Length;
        significant = significant.TrimEnd('0');
        if (significant.Length == 0)
        {
            return "0";
        }

        StringBuilder text = new();
        if (pointPosition <= 0)
        {
            return text.Append("0.").Append('0', -pointPosition).Append(significant).ToString();
        }

        if (pointPosition >= significant.Length)
        {
            return text.Append(significant).Append('0', pointPosition - significant.Length).ToString();
        }

        return text.Append(significant, 0, pointPosition).Append('.').Append(significant, pointPosition, significant.Length - pointPosition).ToString();
    }
}
