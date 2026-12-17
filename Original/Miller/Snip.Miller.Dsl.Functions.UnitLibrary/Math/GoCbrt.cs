namespace Snip.Miller.Dsl.Functions.MathFunctions;

/// <summary>
/// Go's <c>math.Cbrt</c>, ported from go1.24.0's <c>src/math/cbrt.go</c> (BSD-3-Clause, from FreeBSD's
/// <c>s_cbrt.c</c>, Copyright (C) 1993 by Sun Microsystems, Inc.; permission to use, copy, modify and
/// distribute this software is freely granted, provided that this notice is preserved). The BCL's
/// <c>Math.Cbrt</c> calls the platform's C library, whose answers differ by platform (glibc gives
/// 3.0000000000000004 for the cube root of 27); Go's own algorithm gives Miller's answer everywhere.
/// </summary>
internal static class GoCbrt
{
    private const ulong B1 = 715094163;
    private const ulong B2 = 696219795;
    private const double C = 5.42857142857142815906e-01;
    private const double D = -7.05306122448979611050e-01;
    private const double E = 1.41428571428571436819e+00;
    private const double F = 1.60714285714285720630e+00;
    private const double G = 3.57142857142857150787e-01;
    private const double SmallestNormal = 2.22507385850720138309e-308;
    private const double Two54 = 1L << 54;

    /// <summary>Go's <c>math.Cbrt</c>: the cube root of x.</summary>
    /// <param name="x">The argument.</param>
    /// <returns>The cube root of x; x itself for zero, NaN and the infinities.</returns>
    public static double Cbrt(double x)
    {
        if (x == 0 || !double.IsFinite(x))
        {
            return x;
        }

        double root = PositiveCbrt(Math.Abs(x));
        return x < 0 ? -root : root;
    }

    /// <summary>Go's cube root of a positive finite x: a 5-bit estimate, refined to 23 bits, then one Newton step.</summary>
    private static double PositiveCbrt(double x)
    {
        double t = RoughCbrt(x);

        double r = t * t / x;
        double s = C + (r * t);
        t *= G + (F / (s + E + (D / s)));

        t = BitConverter.UInt64BitsToDouble((BitConverter.DoubleToUInt64Bits(t) & (0xFFFFFFFFCUL << 28)) + (1UL << 30));

        s = t * t;
        r = x / s;
        double w = t + t;
        r = (r - t) / (w + r);
        return t + (t * r);
    }

    /// <summary>Go's cube root to 5 bits, scaling a subnormal x by 2**54 first.</summary>
    private static double RoughCbrt(double x)
    {
        if (x < SmallestNormal)
        {
            return BitConverter.UInt64BitsToDouble((BitConverter.DoubleToUInt64Bits(Two54 * x) / 3) + (B2 << 32));
        }

        return BitConverter.UInt64BitsToDouble((BitConverter.DoubleToUInt64Bits(x) / 3) + (B1 << 32));
    }
}
