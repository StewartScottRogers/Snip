namespace Snip.Miller.Dsl.Functions.MathFunctions;

/// <summary>
/// Go's <c>math.Log1p</c>, ported from go1.24.0's <c>src/math/log1p.go</c> (BSD-3-Clause, from FreeBSD's
/// <c>s_log1p.c</c>, Copyright (C) 1993 by Sun Microsystems, Inc.; permission to use, copy, modify and
/// distribute this software is freely granted, provided that this notice is preserved). The BCL's
/// <c>double.LogP1</c> is <c>Log(x + 1)</c>, which loses the digits Miller's <c>log1p</c> keeps near zero.
/// </summary>
internal static class GoLog1p
{
    private const double Sqrt2M1 = 4.142135623730950488017e-01;
    private const double Sqrt2HalfM1 = -2.928932188134524755992e-01;
    private const double Small = 1.0 / (1 << 29);
    private const double Tiny = 1.0 / (1L << 54);
    private const double Two53 = 1L << 53;
    private const double Ln2Hi = 6.93147180369123816490e-01;
    private const double Ln2Lo = 1.90821492927058770002e-10;
    private const double Lp1 = 6.666666666666735130e-01;
    private const double Lp2 = 3.999999999940941908e-01;
    private const double Lp3 = 2.857142874366239149e-01;
    private const double Lp4 = 2.222219843214978396e-01;
    private const double Lp5 = 1.818357216161805012e-01;
    private const double Lp6 = 1.531383769920937332e-01;
    private const double Lp7 = 1.479819860511658591e-01;

    /// <summary>Go's <c>math.Log1p</c>: the natural log of 1 + x, accurate when x is near zero.</summary>
    /// <param name="x">The argument.</param>
    /// <returns>log(1 + x).</returns>
    public static double Log1p(double x)
    {
        if (IsSpecialCase(x))
        {
            return SpecialCase(x);
        }

        double magnitude = Math.Abs(x);
        return magnitude < Sqrt2M1 && x > Sqrt2HalfM1 ? NearZero(x, magnitude) : Reduced(x, magnitude);
    }

    private static bool IsSpecialCase(double x) => x <= -1 || double.IsNaN(x) || double.IsPositiveInfinity(x);

    /// <summary>Go's path for Sqrt(2)/2 - 1 &lt; x &lt; Sqrt(2) - 1: tiny and small x first, then the series.</summary>
    private static double NearZero(double x, double magnitude)
    {
        if (magnitude < Small)
        {
            return magnitude < Tiny ? x : x - (x * x * 0.5);
        }

        return Series(x, 1, 0, 0);
    }

    /// <summary>Go's special cases: -inf at -1, +inf at +inf, and NaN below -1 and for NaN.</summary>
    private static double SpecialCase(double x)
    {
        if (x == -1)
        {
            return double.NegativeInfinity;
        }

        return double.IsPositiveInfinity(x) ? x : double.NaN;
    }

    private static double Reduced(double x, double magnitude)
    {
        double u = magnitude < Two53 ? 1.0 + x : x;
        ulong iu = BitConverter.DoubleToUInt64Bits(u);
        int k = (int)((iu >> 52) - 1023);
        double c = magnitude < Two53 ? Correction(x, u, k) : 0;
        iu &= 0x000fffffffffffff;
        if (iu < 0x0006a09e667f3bcd)
        {
            u = BitConverter.UInt64BitsToDouble(iu | 0x3ff0000000000000);
        }
        else
        {
            k++;
            u = BitConverter.UInt64BitsToDouble(iu | 0x3fe0000000000000);
            iu = (0x0010000000000000 - iu) >> 2;
        }

        return Series(u - 1.0, iu, k, c);
    }

    private static double Correction(double x, double u, int k) =>
        (k > 0 ? 1.0 - (u - x) : x - (u - 1.0)) / u;

    private static double Series(double f, ulong iu, int k, double c)
    {
        double hfsq = 0.5 * f * f;
        if (iu == 0)
        {
            // 1 + x is a power of two, so f is 0 and k is not (Go's other two cases here cannot be reached).
            return (k * Ln2Hi) + (c + (k * Ln2Lo));
        }

        double s = f / (2.0 + f);
        double z = s * s;
        double r = z * (Lp1 + (z * (Lp2 + (z * (Lp3 + (z * (Lp4 + (z * (Lp5 + (z * (Lp6 + (z * Lp7))))))))))));
        return k == 0
            ? f - (hfsq - (s * (hfsq + r)))
            : (k * Ln2Hi) - ((hfsq - ((s * (hfsq + r)) + ((k * Ln2Lo) + c))) - f);
    }
}
