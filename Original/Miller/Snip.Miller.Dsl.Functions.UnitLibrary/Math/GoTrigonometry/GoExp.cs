namespace Snip.Miller.Dsl.Functions.MathFunctions.GoTrigonometry;

/// <summary>
/// Go's <c>math.Exp</c> as mlr 6.24.0's amd64 build computes it: go1.24.0's assembly <c>archExp</c>
/// (<c>src/math/exp_amd64.s</c>, BSD-3-Clause, Copyright The Go Authors) on its fused-multiply-add path, as on the
/// processors mlr was measured on (ADR-0138, ADR-0306). <c>Math.FusedMultiplyAdd</c> rounds once on every processor, so the
/// answer never depends on the one snip runs on. The BCL's <c>Math.Exp</c> is one unit in the last place off on
/// some arguments. <c>Snip.Miller.Verbs.Stats</c> keeps its own copy as <c>GoMath.Exp</c>.
/// </summary>
internal static class GoExp
{
    private const double Log2E = 1.4426950408889634073599246810018920;
    private const double Ln2Upper = 0.69314718055966295651160180568695068359375;
    private const double Ln2Lower = 0.28235290563031577122588448175013436025525412068e-12;
    private const double Overflow = 7.09782712893384e+02;

    // 1/8!, 1/7!, ... 1/2!, 1: the Taylor series of e**r - 1, divided by r.
    private static readonly double[] TaylorCoefficients =
    [
        2.4801587301587301587e-5, 1.9841269841269841270e-4, 1.3888888888888888889e-3, 8.3333333333333333333e-3,
        4.1666666666666666667e-2, 1.6666666666666666667e-1, 0.5, 1.0,
    ];

    /// <summary>Go's <c>math.Exp</c>: e to the power x.</summary>
    /// <param name="x">The power.</param>
    /// <returns>e**x; +inf on overflow, 0 far below the normal range and for -inf, NaN for NaN.</returns>
    public static double Exp(double x)
    {
        if (double.IsNaN(x))
        {
            return x;
        }

        if (x > Overflow)
        {
            return double.PositiveInfinity;
        }

        int exponent = (int)Math.Round(Log2E * x, MidpointRounding.ToEven);
        double reduced = Math.FusedMultiplyAdd(-Ln2Upper, exponent, x);
        reduced = Math.FusedMultiplyAdd(-Ln2Lower, exponent, reduced);
        reduced *= 0.0625;
        double series = TaylorCoefficients[0];
        for (int index = 1; index < TaylorCoefficients.Length; index++)
        {
            series = Math.FusedMultiplyAdd(series, reduced, TaylorCoefficients[index]);
        }

        double expm1 = reduced * series;
        for (int square = 0; square < 3; square++)
        {
            expm1 *= expm1 + 2.0;
        }

        return ScaleByPowerOfTwo(Math.FusedMultiplyAdd(expm1, expm1 + 2.0, 1.0), exponent);
    }

    /// <summary>archExp's own scaling by 2**exponent, whose limits are not quite the true ones.</summary>
    private static double ScaleByPowerOfTwo(double fraction, int exponent) => exponent switch
    {
        // Go answers +inf once the power of two rounds up to 2**1024, a little below the true overflow.
        > 1023 => double.PositiveInfinity,
        >= -1022 => fraction * Math.ScaleB(1.0, exponent),

        // Below the normal range the first product is exact, so only the second one rounds.
        >= -1075 => fraction * Math.ScaleB(1.0, exponent + 1022) * Math.ScaleB(1.0, -1022),
        _ => 0,
    };
}
