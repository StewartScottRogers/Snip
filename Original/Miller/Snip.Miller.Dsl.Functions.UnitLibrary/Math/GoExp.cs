namespace Snip.Miller.Dsl.Functions.MathFunctions;

/// <summary>
/// Go's <c>math.Exp</c> for an x whose result is a normal float, ported from go1.26.10's
/// <c>src/math/exp_amd64.s</c> (BSD-3-Clause, Copyright 2010 The Go Authors; simplified from Naoki Shibata's
/// public domain SLEEF), on the path Go takes on a processor with fused multiply-add. Only
/// <see cref="GoPow"/> calls it, always with |x| below 373; Go's overflow, subnormal and special cases are not
/// ported. Go's arm64 build computes <c>Exp</c> another way, so its last digit can differ (ADR-0184).
/// </summary>
internal static class GoExp
{
    private const double Log2E = 1.4426950408889634073599246810018920;
    private const double Ln2Upper = 0.69314718055966295651160180568695068359375;
    private const double Ln2Lower = 0.28235290563031577122588448175013436025525412068e-12;

    // 1/8!, 1/7!, ... 1/2!, 1: the Taylor series of e**r - 1, divided by r.
    private static readonly double[] TaylorCoefficients =
    [
        2.4801587301587301587e-5, 1.9841269841269841270e-4, 1.3888888888888888889e-3, 8.3333333333333333333e-3,
        4.1666666666666666667e-2, 1.6666666666666666667e-1, 0.5, 1.0,
    ];

    /// <summary>Go's amd64 <c>math.Exp</c>: e**(r/16) - 1 from its series, squared up four times, times 2**k.</summary>
    /// <param name="x">An exponent for which e**x is a normal float.</param>
    /// <returns>e**x.</returns>
    public static double ExpWithNormalResult(double x)
    {
        double k = Math.Round(Log2E * x, MidpointRounding.ToEven);
        double reduced = Math.FusedMultiplyAdd(-Ln2Upper, k, x);
        reduced = Math.FusedMultiplyAdd(-Ln2Lower, k, reduced);
        reduced *= 0.0625;
        double series = TaylorCoefficients[0];
        for (int index = 1; index < TaylorCoefficients.Length; index++)
        {
            series = Math.FusedMultiplyAdd(series, reduced, TaylorCoefficients[index]);
        }

        double expMinusOne = reduced * series;
        for (int square = 0; square < 3; square++)
        {
            expMinusOne *= expMinusOne + 2.0;
        }

        return Math.ScaleB(Math.FusedMultiplyAdd(expMinusOne, expMinusOne + 2.0, 1.0), (int)k);
    }
}
