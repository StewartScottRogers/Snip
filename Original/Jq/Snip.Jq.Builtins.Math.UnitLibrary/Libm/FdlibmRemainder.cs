namespace Snip.Jq.Builtins.Math.Libm;

/// <summary>
/// C's <c>remainder</c> (and glibc's <c>drem</c>), translated from fdlibm's e_remainder.c as FreeBSD's msun keeps it:
/// x - n·y for the integer n nearest x/y, halves to even, computed exactly.
/// </summary>
/// <remarks>
/// Copyright (C) 1993 by Sun Microsystems, Inc. All rights reserved. Developed at SunSoft, a Sun Microsystems, Inc.
/// business. Permission to use, copy, modify, and distribute this software is freely granted, provided that this
/// notice is preserved.
/// </remarks>
internal static class FdlibmRemainder
{
    private const double SmallestNormalTimesTwo = 4.4501477170144028e-308;

    /// <summary>Gets the remainder of x divided by y.</summary>
    /// <param name="x">The dividend.</param>
    /// <param name="y">The divisor.</param>
    /// <returns>The remainder; not a number when y is zero or x infinite, x itself when y is infinite.</returns>
    public static double Remainder(double x, double y)
    {
        if (y == 0 || !double.IsFinite(x) || double.IsNaN(y))
        {
            return x * y / (x * y);
        }

        double p = double.Abs(y);
        double belowTwoP = p <= double.MaxValue / 2 ? x % (p + p) : x;
        double magnitude = Nearest(double.Abs(belowTwoP), p);
        return double.IsNegative(belowTwoP) ? -magnitude : magnitude;
    }

    /// <summary>Gets |x| less the multiple of p nearest it, for 0 &lt;= |x| &lt; 2p.</summary>
    private static double Nearest(double x, double p)
    {
        if (x == p)
        {
            return 0.0;
        }

        return p < SmallestNormalTimesTwo ? ReduceTiny(x, p) : Reduce(x, p);
    }

    private static double ReduceTiny(double x, double p)
    {
        if (x + x > p)
        {
            x -= p;
            if (x + x >= p)
            {
                x -= p;
            }
        }

        return x;
    }

    private static double Reduce(double x, double p)
    {
        double half = 0.5 * p;
        if (x > half)
        {
            x -= p;
            if (x >= half)
            {
                x -= p;
            }
        }

        return x;
    }
}
