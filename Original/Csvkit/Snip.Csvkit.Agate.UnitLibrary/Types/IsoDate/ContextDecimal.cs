using System.Globalization;
using System.Numerics;

namespace Snip.Csvkit.Agate.Types.IsoDate;

/// <summary>
/// The non-negative <c>decimal.Decimal</c> arithmetic isodate 0.7.2's <c>parse_time</c> does
/// (CPython 3.14 <c>Lib/_pydecimal.py</c>): a coefficient and an exponent, each subtraction and
/// multiplication exact and then rounded by <c>_fix</c> to the default context's 28 digits,
/// <c>ROUND_HALF_EVEN</c>.
/// </summary>
/// <param name="Coefficient">The non-negative coefficient.</param>
/// <param name="Exponent">The power of ten the coefficient is scaled by.</param>
internal readonly record struct ContextDecimal(BigInteger Coefficient, int Exponent)
{
    private const int Precision = 28;

    /// <summary>Ports <c>Decimal(text)</c> for ASCII digits with an optional <c>.</c> and fraction, exactly.</summary>
    /// <param name="text">The digits, such as <c>12.5</c>.</param>
    /// <returns>The value.</returns>
    public static ContextDecimal Parse(string text)
    {
        int point = text.IndexOf('.', StringComparison.Ordinal);
        string digits = point < 0 ? text : string.Concat(text.AsSpan(0, point), text.AsSpan(point + 1));
        int exponent = point < 0 ? 0 : point + 1 - text.Length;
        return new ContextDecimal(BigInteger.Parse(digits, NumberStyles.None, CultureInfo.InvariantCulture), exponent);
    }

    /// <summary>Ports <c>int(Decimal)</c>, which truncates toward zero.</summary>
    /// <returns>The whole part.</returns>
    public BigInteger Truncate() =>
        Exponent >= 0 ? Coefficient * BigInteger.Pow(10, Exponent) : BigInteger.Divide(Coefficient, BigInteger.Pow(10, -Exponent));

    /// <summary>Ports <c>self - int(self)</c>: the fraction, rounded by <c>_fix</c>.</summary>
    /// <returns>The fraction.</returns>
    public ContextDecimal FractionPart()
    {
        int exponent = Math.Min(Exponent, 0);
        BigInteger whole = Truncate() * BigInteger.Pow(10, -exponent);
        BigInteger scaled = Coefficient * BigInteger.Pow(10, Exponent - exponent);
        return Fix(scaled - whole, exponent);
    }

    /// <summary>Ports <c>self * multiplier</c> for a whole number, rounded by <c>_fix</c>.</summary>
    /// <param name="multiplier">The non-negative whole number.</param>
    /// <returns>The product.</returns>
    public ContextDecimal Multiply(int multiplier) => Fix(Coefficient * multiplier, Exponent);

    /// <summary>Ports <c>quantize(Decimal('.000001'), rounding=ROUND_FLOOR)</c> for a non-negative value.</summary>
    /// <returns>The value with exponent -6, rounded down.</returns>
    public ContextDecimal QuantizeFloorToMicroseconds() =>
        Exponent >= -6
            ? new ContextDecimal(Coefficient * BigInteger.Pow(10, Exponent + 6), -6)
            : new ContextDecimal(BigInteger.Divide(Coefficient, BigInteger.Pow(10, -6 - Exponent)), -6);

    /// <summary>Ports <c>to_integral()</c>, which rounds by the context's <c>ROUND_HALF_EVEN</c>.</summary>
    /// <returns>The nearest whole number, ties to even.</returns>
    public BigInteger ToIntegral() =>
        Exponent >= 0 ? Truncate() : RoundHalfEven(Coefficient, BigInteger.Pow(10, -Exponent));

    /// <summary>Ports <c>_fix</c>'s rounding to the context precision: at most 28 digits, ties to even.</summary>
    private static ContextDecimal Fix(BigInteger coefficient, int exponent)
    {
        int excess = coefficient.IsZero ? 0 : coefficient.ToString(CultureInfo.InvariantCulture).Length - Precision;
        if (excess <= 0)
        {
            return new ContextDecimal(coefficient, exponent);
        }

        BigInteger rounded = RoundHalfEven(coefficient, BigInteger.Pow(10, excess));
        return rounded == BigInteger.Pow(10, Precision)
            ? new ContextDecimal(rounded / 10, exponent + excess + 1)
            : new ContextDecimal(rounded, exponent + excess);
    }

    private static BigInteger RoundHalfEven(BigInteger value, BigInteger divisor)
    {
        BigInteger quotient = BigInteger.DivRem(value, divisor, out BigInteger remainder);
        int comparison = (remainder * 2).CompareTo(divisor);
        return comparison > 0 || (comparison == 0 && !quotient.IsEven) ? quotient + 1 : quotient;
    }
}
