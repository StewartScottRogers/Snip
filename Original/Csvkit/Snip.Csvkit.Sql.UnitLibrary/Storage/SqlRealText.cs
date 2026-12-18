using System.Globalization;

namespace Snip.Csvkit.Sql.Storage;

/// <summary>
/// Writes a REAL as text the way SQLite 3.50.4 does when it converts a REAL to TEXT: 15 significant digits
/// (<c>datatype3.html</c> section 3, "only the first 15 significant decimal digits of the number are preserved"),
/// trailing zeros dropped but always one digit after the point, and exponent form below 1e-4 or from 1e15 on, with a
/// sign and at least two exponent digits. Observed from the sqlite3 3.50.4 shell: <c>100000000000000.0</c>,
/// <c>1.0e+15</c>, <c>1.0e-05</c>, <c>0.333333333333333</c>, <c>Inf</c>, <c>-Inf</c>, and <c>0.0</c> for negative zero.
/// </summary>
internal static class SqlRealText
{
    private const int SignificantDigits = 15;

    /// <summary>The text SQLite gives <paramref name="value"/>.</summary>
    /// <param name="value">The REAL.</param>
    /// <returns>The text.</returns>
    internal static string Format(double value)
    {
        if (value == 0)
        {
            return "0.0";
        }

        string sign = value < 0 ? "-" : string.Empty;
        return sign + (double.IsInfinity(value) ? "Inf" : FormatMagnitude(Math.Abs(value)));
    }

    /// <summary>A finite, positive number's 15 significant digits, positional or in exponent form.</summary>
    private static string FormatMagnitude(double magnitude)
    {
        string scientific = magnitude.ToString("E14", CultureInfo.InvariantCulture);
        int exponentAt = scientific.IndexOf('E', StringComparison.Ordinal);
        string digits = (scientific[0] + scientific[2..exponentAt]).TrimEnd('0');
        int exponent = int.Parse(scientific[(exponentAt + 1)..], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        return exponent < -4 || exponent >= SignificantDigits ? Scientific(digits, exponent) : Positional(digits, exponent);
    }

    private static string Scientific(string digits, int exponent) =>
        WithPoint(digits, 1) + "e" + (exponent < 0 ? "-" : "+") + Math.Abs(exponent).ToString("00", CultureInfo.InvariantCulture);

    private static string Positional(string digits, int exponent) =>
        exponent < 0
            ? "0." + new string('0', -exponent - 1) + digits
            : WithPoint(digits.PadRight(exponent + 1, '0'), exponent + 1);

    /// <summary>The digits with a point after the first <paramref name="wholeDigits"/>, and <c>0</c> if none follow.</summary>
    private static string WithPoint(string digits, int wholeDigits)
    {
        string fraction = digits[wholeDigits..];
        return digits[..wholeDigits] + "." + (fraction.Length == 0 ? "0" : fraction);
    }
}
