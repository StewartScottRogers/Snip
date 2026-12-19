using System.Globalization;
using System.Numerics;

namespace Snip.Csvkit.Sql.Functions.Numeric;

/// <summary>
/// Rounds a REAL to a number of decimal places the way <c>round(X,Y)</c> does in SQLite 3.50.4. The documentation says
/// only "X rounded to Y digits to the right of the decimal point" (<c>lang_corefunc.html</c>); the rest is observed
/// from the sqlite3 3.50.4 shell:
/// <list type="bullet">
/// <item>Halves round away from zero on the double's exact value: <c>round(2.5)</c> is <c>3.0</c>, <c>round(-2.5)</c>
/// is <c>-3.0</c>, <c>round(1.25,1)</c> is <c>1.3</c>, but <c>round(2.675,2)</c> is <c>2.67</c> and
/// <c>round(99.995,2)</c> is <c>100.0</c>, because 2.675 is stored a little below and 99.995 a little above.</item>
/// <item>Y is held to 0..30: <c>round(1.26e-29,35)</c> is <c>1.3e-29</c>.</item>
/// <item>With no places, a magnitude below 2^52 is rounded by adding a half and truncating, so
/// <c>round(0.49999999999999994)</c> is <c>1.0</c>; from 2^52 on every double is whole and is returned as it is.</item>
/// </list>
/// </summary>
internal static class SqlDecimalRounding
{
    /// <summary>The most decimal places <c>round()</c> keeps.</summary>
    internal const int MaximumDecimalPlaces = 30;

    private const double TwoToThe52 = 4503599627370496.0;

    /// <summary>Rounds <paramref name="value"/> to <paramref name="decimalPlaces"/> places, halves away from zero.</summary>
    /// <param name="value">X.</param>
    /// <param name="decimalPlaces">Y, already held to 0..<see cref="MaximumDecimalPlaces"/>.</param>
    /// <returns>The rounded value; an infinity is returned as it is.</returns>
    internal static double Round(double value, int decimalPlaces)
    {
        double magnitude = Math.Abs(value);
        if (!double.IsFinite(magnitude) || magnitude >= TwoToThe52)
        {
            return value;
        }

        double rounded = decimalPlaces == 0 ? Math.Truncate(magnitude + 0.5) : RoundExactly(magnitude, decimalPlaces);
        return value < 0 ? -rounded : rounded;
    }

    /// <summary>Holds a requested Y to the places <see cref="Round"/> takes: negative is 0, beyond 30 is 30.</summary>
    /// <param name="requested">Y as given.</param>
    /// <returns>The places to round to.</returns>
    internal static int HoldDecimalPlaces(long requested) => (int)Math.Clamp(requested, 0, MaximumDecimalPlaces);

    /// <summary>Rounds a finite magnitude below 2^52 at <paramref name="decimalPlaces"/> on its exact binary value.</summary>
    private static double RoundExactly(double magnitude, int decimalPlaces)
    {
        long bits = BitConverter.DoubleToInt64Bits(magnitude);
        int biasedExponent = (int)(bits >> 52);
        long fraction = bits & 0xF_FFFF_FFFF_FFFF;
        BigInteger significand = biasedExponent == 0 ? fraction : fraction | (1L << 52);
        int binaryPlaces = biasedExponent == 0 ? 1074 : 1075 - biasedExponent;

        BigInteger denominator = BigInteger.One << binaryPlaces;
        BigInteger quotient = BigInteger.DivRem(significand * BigInteger.Pow(10, decimalPlaces), denominator, out BigInteger remainder);
        if (remainder * 2 >= denominator)
        {
            quotient += 1;
        }

        string decimalText = quotient.ToString(CultureInfo.InvariantCulture) + "e-" + decimalPlaces.ToString(CultureInfo.InvariantCulture);
        return double.Parse(decimalText, NumberStyles.Float, CultureInfo.InvariantCulture);
    }
}
