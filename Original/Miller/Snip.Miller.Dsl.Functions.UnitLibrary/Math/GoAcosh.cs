namespace Snip.Miller.Dsl.Functions.MathFunctions;

/// <summary>
/// Go's <c>math.Acosh</c>, ported from go1.24.0's <c>src/math/acosh.go</c> (BSD-3-Clause, from FreeBSD's
/// <c>e_acosh.c</c>, Copyright (C) 1993 by Sun Microsystems, Inc.; permission to use, copy, modify and
/// distribute this software is freely granted, provided that this notice is preserved). The BCL's
/// <c>Math.Acosh</c> calls the platform's C library, whose last digit differs by platform (glibc gives
/// 1.3169578969248168 for 2); Go's own formula over <see cref="GoLog1p"/> and <see cref="GoLog"/> gives Miller's answer everywhere.
/// </summary>
internal static class GoAcosh
{
    private const double Large = 1 << 28;
    private const double Ln2 = 0.693147180559945309417232121458176568;

    /// <summary>Go's <c>math.Acosh</c>: the inverse hyperbolic cosine of x.</summary>
    /// <param name="x">The argument.</param>
    /// <returns>acosh(x); NaN below 1 and for NaN, +inf for +inf.</returns>
    public static double Acosh(double x)
    {
        if (x < 1 || double.IsNaN(x))
        {
            return double.NaN;
        }

        if (double.IsPositiveInfinity(x))
        {
            return x;
        }

        return x > 2 ? AboveTwo(x) : UpToTwo(x);
    }

    /// <summary>Go's path for 1 &lt;= x &lt;= 2: log1p(t + sqrt(2t + t*t)) with t = x - 1, and 0 at 1.</summary>
    private static double UpToTwo(double x)
    {
        if (x == 1)
        {
            return 0;
        }

        double t = x - 1;
        return GoLog1p.Log1p(t + Math.Sqrt((2 * t) + (t * t)));
    }

    /// <summary>Go's path for x &gt; 2: Go's log(x) + ln 2 from 2**28 up, log(2x - 1/(x + sqrt(x*x - 1))) below.</summary>
    private static double AboveTwo(double x) =>
        x >= Large ? GoLog.LogOfPositiveNormal(x) + Ln2 : GoLog.LogOfPositiveNormal((2 * x) - (1 / (x + Math.Sqrt((x * x) - 1))));
}
