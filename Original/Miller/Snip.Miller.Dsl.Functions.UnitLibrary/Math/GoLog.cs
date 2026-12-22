namespace Snip.Miller.Dsl.Functions.MathFunctions;

/// <summary>
/// Go's <c>math.Log</c> for a positive finite x, as mlr's amd64 build computes it: ported from Go's
/// <c>src/math/log.go</c> and <c>log_amd64.s</c> (BSD-3-Clause, Copyright 2009 The Go Authors, from FreeBSD's
/// <c>e_log.c</c>, Copyright (C) 1993 by Sun Microsystems, Inc.; permission to use, copy, modify and distribute
/// this software is freely granted, provided that this notice is preserved). The assembly, unlike
/// <c>log.go</c>, does not normalize a subnormal x, so its answer for one is only roughly right, and snip gives
/// the same. Go's special cases are not ported: <see cref="GoAcosh"/> and <see cref="GoPow"/> never pass them. The BCL's
/// <c>Math.Log</c> calls the platform's C library, whose last digit can differ from Go's (it gives
/// 1.762747174039086 where Go's acosh(3) gives 1.7627471740390859).
/// </summary>
internal static class GoLog
{
    private const double Ln2Hi = 6.93147180369123816490e-01;
    private const double Ln2Lo = 1.90821492927058770002e-10;
    private const double L1 = 6.666666666666735130e-01;
    private const double L2 = 3.999999999940941908e-01;
    private const double L3 = 2.857142874366239149e-01;
    private const double L4 = 2.222219843214978396e-01;
    private const double L5 = 1.818357216161805012e-01;
    private const double L6 = 1.531383769920937332e-01;
    private const double L7 = 1.479819860511658591e-01;
    private const double HalfSqrt2 = 0.70710678118654752440084436210484903928483593768847;

    /// <summary>
    /// Go's amd64 <c>math.Log</c> of a positive x: x reduced to f1 * 2**k with Sqrt(2)/2 &lt; f1 &lt;= Sqrt(2),
    /// then Go's series for log(f1).
    /// </summary>
    /// <param name="x">A positive, finite argument.</param>
    /// <returns>The natural log of x.</returns>
    public static double LogOfPositive(double x)
    {
        ulong bits = BitConverter.DoubleToUInt64Bits(x);
        int ki = (int)(bits >> 52) - 1022;
        double f1 = BitConverter.UInt64BitsToDouble((bits & 0x000fffffffffffffUL) | (1022UL << 52));
        if (f1 <= HalfSqrt2)
        {
            f1 *= 2;
            ki--;
        }

        double f = f1 - 1;
        double k = ki;
        double s = f / (2 + f);
        double s2 = s * s;
        double s4 = s2 * s2;
        double t1 = s2 * (L1 + (s4 * (L3 + (s4 * (L5 + (s4 * L7))))));
        double t2 = s4 * (L2 + (s4 * (L4 + (s4 * L6))));
        double r = t1 + t2;
        double hfsq = 0.5 * f * f;
        return (k * Ln2Hi) - ((hfsq - ((s * (hfsq + r)) + (k * Ln2Lo))) - f);
    }
}
