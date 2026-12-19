using System.Globalization;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Scalar;

/// <summary>
/// A REAL as <c>quote()</c> writes it, so that reading the literal back gives the same number. Observed, sqlite3 3.50.4:
/// the text a REAL converts to (15 significant digits, <c>quote(0.1)</c> is <c>0.1</c>) when that reads back exactly;
/// otherwise every digit with the exponent form of <c>printf('%!.20e')</c> (<c>quote(1e16+2)</c> is
/// <c>1.0000000000000002e+16</c>); and <c>9.0e+999</c> for infinity.
/// </summary>
internal static class SqlQuotedReal
{
    /// <summary>The literal for <paramref name="real"/>.</summary>
    internal static string Format(double real)
    {
        if (double.IsInfinity(real))
        {
            return real > 0 ? "9.0e+999" : "-9.0e+999";
        }

        string text = SqlRealText.Format(real);
        return double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture) == real ? text : EveryDigit(real);
    }

    // Reached only when 15 digits do not read back, so there are always more than 15 to write.
    private static string EveryDigit(double real)
    {
        SqlDecimalDigits digits = SqlDecimalDigits.Of(Math.Abs(real));
        int exponent = digits.PointPosition - 1;
        return (real < 0 ? "-" : string.Empty) + digits.Digits[0] + "." + digits.Digits[1..] + "e"
            + (exponent < 0 ? "-" : "+") + Math.Abs(exponent).ToString("00", CultureInfo.InvariantCulture);
    }
}
