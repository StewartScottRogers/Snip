namespace Snip.Miller.Dsl.Functions.MathFunctions.GoTrigonometry;

/// <summary>
/// Go's <c>math.Asinh</c>, ported from go1.24.0's <c>src/math/asinh.go</c> (BSD-3-Clause, from FreeBSD's
/// <c>s_asinh.c</c>, Copyright (C) 1993 by Sun Microsystems, Inc.; permission to use, copy, modify and
/// distribute this software is freely granted, provided that this notice is preserved). The BCL's
/// <c>Math.Asinh</c> calls the platform's C library, whose last digit differs from Go's on some arguments; Go's
/// formulas over <see cref="GoLog"/> and <see cref="GoLog1p"/> give Miller's answer everywhere.
/// </summary>
internal static class GoAsinh
{
    private const double Ln2 = 6.93147180559945286227e-01;
    private const double NearZero = 1.0 / (1 << 28);
    private const double Large = 1 << 28;

    /// <summary>Go's <c>math.Asinh</c>: the inverse hyperbolic sine of x.</summary>
    /// <param name="x">The argument.</param>
    /// <returns>asinh(x); x itself for ±0, the infinities and NaN.</returns>
    public static double Asinh(double x) =>
        double.IsFinite(x) ? double.CopySign(OfMagnitude(Math.Abs(x)), x) : x;

    /// <summary>Go's four ranges: x itself below 2**-28, log1p up to 2, log up to 2**28, and log(x) + ln 2 above.</summary>
    private static double OfMagnitude(double x) => x switch
    {
        > Large => GoLog.LogOfPositiveNormal(x) + Ln2,
        > 2 => GoLog.LogOfPositiveNormal((2 * x) + (1 / (Math.Sqrt((x * x) + 1) + x))),
        < NearZero => x,
        _ => GoLog1p.Log1p(x + (x * x / (1 + Math.Sqrt(1 + (x * x))))),
    };
}
