namespace Snip.Miller.Dsl.Functions.MathFunctions;

/// <summary>
/// Go's <c>math.Atanh</c>, ported from go1.24.0's <c>src/math/atanh.go</c> (BSD-3-Clause, from FreeBSD's
/// <c>e_atanh.c</c>, Copyright (C) 1993 by Sun Microsystems, Inc.; permission to use, copy, modify and
/// distribute this software is freely granted, provided that this notice is preserved). The BCL's
/// <c>Math.Atanh</c> calls the platform's C library, which differs from Go in the last digit (Windows gives
/// 0.5493061443340549 for atanh(0.5), mlr 0.5493061443340548); Go's formula over <see cref="GoLog1p"/> gives
/// Miller's answer everywhere.
/// </summary>
internal static class GoAtanh
{
    private const double NearZero = 1.0 / (1 << 28);

    /// <summary>Go's <c>math.Atanh</c>: the inverse hyperbolic tangent of x.</summary>
    /// <param name="x">The argument.</param>
    /// <returns>atanh(x); ±inf at ±1, ±0 for ±0, NaN outside [-1, 1] and for NaN.</returns>
    public static double Atanh(double x)
    {
        double magnitude = Math.Abs(x);
        if (double.IsNaN(x) || magnitude > 1)
        {
            return double.NaN;
        }

        if (magnitude == 1)
        {
            return double.CopySign(double.PositiveInfinity, x);
        }

        return x < 0 ? -OfMagnitude(magnitude) : OfMagnitude(x);
    }

    /// <summary>Go's <c>atanh</c> for 0 &lt;= x &lt; 1: x itself below 2**-28, then two log1p forms split at 0.5.</summary>
    private static double OfMagnitude(double x)
    {
        if (x < NearZero)
        {
            return x;
        }

        if (x < 0.5)
        {
            double twice = x + x;
            return 0.5 * GoLog1p.Log1p(twice + (twice * x / (1 - x)));
        }

        return 0.5 * GoLog1p.Log1p((x + x) / (1 - x));
    }
}
