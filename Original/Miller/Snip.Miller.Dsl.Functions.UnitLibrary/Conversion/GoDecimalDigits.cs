using System.Globalization;
using System.Numerics;

namespace Snip.Miller.Dsl.Functions.ConversionFunctions;

/// <summary>
/// The decimal digits of a non-negative float as Go's <c>strconv</c> holds them: the value is
/// <c>0.Digits × 10^PointPosition</c>, with no leading or trailing zeros (zero has no digits).
/// </summary>
/// <param name="Digits">The significant digits.</param>
/// <param name="PointPosition">Where the decimal point goes, counted from the first digit.</param>
internal readonly record struct GoDecimalDigits(string Digits, int PointPosition)
{
    /// <summary>Gets the exact decimal expansion of <paramref name="magnitude"/>, which every double has.</summary>
    /// <param name="magnitude">A finite, non-negative float.</param>
    /// <returns>Its digits.</returns>
    public static GoDecimalDigits Exact(double magnitude)
    {
        long bits = BitConverter.DoubleToInt64Bits(magnitude);
        int biasedExponent = (int)((bits >> 52) & 0x7FF);
        long fraction = bits & ((1L << 52) - 1);
        long mantissa = biasedExponent == 0 ? fraction : fraction | (1L << 52);
        int exponent = biasedExponent == 0 ? -1074 : biasedExponent - 1075;
        BigInteger whole = exponent >= 0 ? new BigInteger(mantissa) << exponent : mantissa * BigInteger.Pow(5, -exponent);
        string digits = whole.ToString(CultureInfo.InvariantCulture);
        return Trimmed(digits, digits.Length - Math.Max(0, -exponent));
    }

    /// <summary>Gets the shortest digits that read back as <paramref name="magnitude"/>.</summary>
    /// <param name="magnitude">A finite, non-negative float.</param>
    /// <returns>Its shortest digits.</returns>
    public static GoDecimalDigits Shortest(double magnitude)
    {
        string text = magnitude.ToString("R", CultureInfo.InvariantCulture);
        int exponentAt = text.IndexOf('E', StringComparison.Ordinal);
        int exponent = exponentAt < 0 ? 0 : int.Parse(text.AsSpan(exponentAt + 1), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        string mantissa = exponentAt < 0 ? text : text[..exponentAt];
        int pointAt = mantissa.IndexOf('.', StringComparison.Ordinal);
        int integerDigits = pointAt < 0 ? mantissa.Length : pointAt;
        return Trimmed(mantissa.Replace(".", string.Empty, StringComparison.Ordinal), integerDigits + exponent);
    }

    /// <summary>Rounds to <paramref name="count"/> digits as Go's <c>decimal.Round</c> does: half to even on the exact value.</summary>
    /// <param name="count">How many digits to keep; nothing changes when it is negative or at least the digit count.</param>
    /// <returns>The rounded digits.</returns>
    public GoDecimalDigits Round(int count)
    {
        if (count < 0 || count >= this.Digits.Length)
        {
            return this;
        }

        return this.ShouldRoundUp(count) ? this.RoundUp(count) : Trimmed(this.Digits[..count], this.PointPosition);
    }

    private static GoDecimalDigits Trimmed(string digits, int pointPosition)
    {
        string significant = digits.TrimStart('0');
        pointPosition -= digits.Length - significant.Length;
        significant = significant.TrimEnd('0');
        return new(significant, significant.Length == 0 ? 0 : pointPosition);
    }

    private bool ShouldRoundUp(int count)
    {
        if (this.Digits[count] == '5' && count + 1 == this.Digits.Length)
        {
            return count > 0 && (this.Digits[count - 1] - '0') % 2 == 1;
        }

        return this.Digits[count] >= '5';
    }

    private GoDecimalDigits RoundUp(int count)
    {
        int index = count - 1;
        while (index >= 0 && this.Digits[index] == '9')
        {
            index--;
        }

        return index < 0
            ? new("1", this.PointPosition + 1)
            : new(this.Digits[..index] + (char)(this.Digits[index] + 1), this.PointPosition);
    }
}
