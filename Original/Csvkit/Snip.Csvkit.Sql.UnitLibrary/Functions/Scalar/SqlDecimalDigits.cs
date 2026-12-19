using System.Globalization;
using System.Numerics;
using System.Text;

namespace Snip.Csvkit.Sql.Functions.Scalar;

/// <summary>
/// A non-negative number's decimal digits, as SQLite's <c>printf()</c> and <c>quote()</c> write a REAL: the value is
/// <c>0.Digits × 10^PointPosition</c>. A double is read to 18 or 19 significant digits (the most a 64-bit integer below
/// 9223372036854774784 holds) and those are rounded half up to the digits a conversion asks for. Observed from sqlite3
/// 3.50.4: <c>printf('%.20f', 0.1)</c> is <c>0.10000000000000000000</c> (at most 16 significant digits) and
/// <c>printf('%!.20f', 0.1)</c> <c>0.1000000000000000055</c> (19 with the <c>!</c> flag). These digits are the exact
/// value's, truncated; SQLite computes them in double-double arithmetic, so past the 17th digit they can differ in the
/// last place (ADR-0167).
/// </summary>
/// <param name="Digits">The significant digits, without trailing zeros; <c>0</c> for zero.</param>
/// <param name="PointPosition">Where the decimal point sits relative to the first digit.</param>
internal readonly record struct SqlDecimalDigits(string Digits, int PointPosition)
{
    private const int MostDigits = 19;
    private static readonly BigInteger NineteenDigitLimit = BigInteger.Parse("9223372036854774784", CultureInfo.InvariantCulture);

    /// <summary>Zero.</summary>
    internal static SqlDecimalDigits Zero { get; } = new("0", 1);

    /// <summary>The digits of a finite, non-negative double.</summary>
    internal static SqlDecimalDigits Of(double magnitude)
    {
        if (magnitude == 0)
        {
            return Zero;
        }

        long bits = BitConverter.DoubleToInt64Bits(magnitude);
        int biasedExponent = (int)(bits >> 52);
        long fraction = bits & 0xF_FFFF_FFFF_FFFF;
        long mantissa = biasedExponent == 0 ? fraction : fraction | (1L << 52);
        int binaryExponent = Math.Max(biasedExponent, 1) - 1075;
        BigInteger whole = binaryExponent >= 0
            ? new BigInteger(mantissa) << binaryExponent
            : mantissa * BigInteger.Pow(5, -binaryExponent);
        string all = whole.ToString(CultureInfo.InvariantCulture);
        string kept = all.Length >= MostDigits ? all[..MostDigits] : all.PadRight(MostDigits, '0');
        if (BigInteger.Parse(kept, CultureInfo.InvariantCulture) > NineteenDigitLimit)
        {
            kept = kept[..(MostDigits - 1)];
        }

        return new SqlDecimalDigits(kept.TrimEnd('0'), all.Length + Math.Min(binaryExponent, 0));
    }

    /// <summary>The digit at <paramref name="index"/> (0 is the first), or <c>0</c> before or after them.</summary>
    internal char DigitAt(int index) => index >= 0 && index < Digits.Length ? Digits[index] : '0';

    /// <summary><paramref name="count"/> digits from <paramref name="start"/> on, zeros where there are none.</summary>
    internal string DigitsFrom(int start, int count)
    {
        StringBuilder digits = new(count);
        for (int index = start; index < start + count; index++)
        {
            digits.Append(DigitAt(index));
        }

        return digits.ToString();
    }

    /// <summary>
    /// The digits rounded half up to <paramref name="significant"/> significant digits. At 0 the first digit decides
    /// between zero and one unit at the place before it; below 0 the value is zero.
    /// </summary>
    internal SqlDecimalDigits RoundTo(int significant)
    {
        if (significant >= Digits.Length)
        {
            return this;
        }

        if (significant <= 0)
        {
            return significant == 0 && Digits[0] >= '5' ? new SqlDecimalDigits("1", PointPosition + 1) : Zero;
        }

        string kept = Digits[..significant];
        return Digits[significant] >= '5' ? RoundUp(kept) : new SqlDecimalDigits(kept.TrimEnd('0'), PointPosition);
    }

    private SqlDecimalDigits RoundUp(string kept)
    {
        string carried = (BigInteger.Parse(kept, CultureInfo.InvariantCulture) + 1).ToString(CultureInfo.InvariantCulture);
        int pointPosition = PointPosition + (carried.Length - kept.Length);
        return new SqlDecimalDigits(carried.TrimEnd('0'), pointPosition);
    }
}
