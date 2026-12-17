namespace Snip.Miller.Dsl.Functions.MathFunctions;

/// <summary>
/// Go's <c>math.Expm1</c>, ported from go1.24.0's <c>src/math/expm1.go</c> (BSD-3-Clause, from FreeBSD's
/// <c>s_expm1.c</c>, Copyright (C) 1993 by Sun Microsystems, Inc.; permission to use, copy, modify and
/// distribute this software is freely granted, provided that this notice is preserved). The BCL's
/// <c>double.ExpM1</c> is <c>Exp(x) - 1</c>, which loses the digits Miller's <c>expm1</c> keeps near zero.
/// </summary>
internal static class GoExpm1
{
    private const double Othreshold = 7.09782712893383973096e+02;
    private const double Ln2X56 = 3.88162421113569373274e+01;
    private const double Ln2HalfX3 = 1.03972077083991796413e+00;
    private const double Ln2Half = 3.46573590279972654709e-01;
    private const double Ln2Hi = 6.93147180369123816490e-01;
    private const double Ln2Lo = 1.90821492927058770002e-10;
    private const double InvLn2 = 1.44269504088896338700e+00;
    private const double Tiny = 1.0 / (1L << 54);
    private const double Q1 = -3.33333333333331316428e-02;
    private const double Q2 = 1.58730158725481460165e-03;
    private const double Q3 = -7.93650757867487942473e-05;
    private const double Q4 = 4.00821782732936239552e-06;
    private const double Q5 = -2.01099218183624371326e-07;

    /// <summary>Go's <c>math.Expm1</c>: e**x - 1, accurate when x is near zero.</summary>
    /// <param name="x">The exponent.</param>
    /// <returns>e**x - 1.</returns>
    public static double Expm1(double x)
    {
        if (double.IsPositiveInfinity(x) || double.IsNaN(x))
        {
            return x;
        }

        double magnitude = Math.Abs(x);
        if (magnitude >= Ln2X56)
        {
            return HugeArgument(x, magnitude);
        }

        return magnitude < Tiny ? x : Reduced(x, magnitude);
    }

    /// <summary>|x| at least 56 ln 2: -1 below zero, infinity past overflow, otherwise reduced as usual.</summary>
    private static double HugeArgument(double x, double magnitude)
    {
        if (x < 0)
        {
            return -1;
        }

        return magnitude >= Othreshold ? double.PositiveInfinity : Reduced(x, magnitude);
    }

    private static double Reduced(double x, double magnitude)
    {
        int k = 0;
        double c = 0;
        if (magnitude > Ln2Half)
        {
            (double hi, double lo, k) = Reduce(x, magnitude);
            x = hi - lo;
            c = (hi - x) - lo;
        }

        double hfx = 0.5 * x;
        double hxs = x * hfx;
        double r1 = 1 + (hxs * (Q1 + (hxs * (Q2 + (hxs * (Q3 + (hxs * (Q4 + (hxs * Q5)))))))));
        double t = 3 - (r1 * hfx);
        double e = hxs * ((r1 - t) / (6.0 - (x * t)));
        if (k == 0)
        {
            return x - ((x * e) - hxs);
        }

        e = (x * (e - c)) - c;
        e -= hxs;
        return Scale(x, e, k);
    }

    private static (double Hi, double Lo, int K) Reduce(double x, double magnitude)
    {
        if (magnitude < Ln2HalfX3)
        {
            return x >= 0 ? (x - Ln2Hi, Ln2Lo, 1) : (x + Ln2Hi, -Ln2Lo, -1);
        }

        int k = (int)(x >= 0 ? (InvLn2 * x) + 0.5 : (InvLn2 * x) - 0.5);
        double t = k;
        return (x - (t * Ln2Hi), t * Ln2Lo, k);
    }

    private static double Scale(double x, double e, int k) => k switch
    {
        -1 => (0.5 * (x - e)) - 0.5,
        1 => x < -0.25 ? -2 * (e - (x + 0.5)) : 1 + (2 * (x - e)),
        _ => ScaleByPowerOfTwo(x, e, k),
    };

    private static double ScaleByPowerOfTwo(double x, double e, int k)
    {
        if (k <= -2 || k > 56)
        {
            return AddToExponent(1 - (e - x), k) - 1;
        }

        if (k < 20)
        {
            double t = BitConverter.UInt64BitsToDouble(0x3ff0000000000000UL - (0x20000000000000UL >> k));
            return AddToExponent(t - (e - x), k);
        }

        double twoToMinusK = BitConverter.UInt64BitsToDouble((ulong)(0x3ff - k) << 52);
        double y = x - (e + twoToMinusK);
        y++;
        return AddToExponent(y, k);
    }

    private static double AddToExponent(double y, int k) =>
        BitConverter.UInt64BitsToDouble(unchecked(BitConverter.DoubleToUInt64Bits(y) + ((ulong)(long)k << 52)));
}
