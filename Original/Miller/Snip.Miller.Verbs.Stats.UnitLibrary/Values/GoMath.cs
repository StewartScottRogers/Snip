namespace Snip.Miller.Verbs.Stats.Values;

/// <summary>
/// Go's <c>math.Log</c>, <c>math.Exp</c> and <c>math.Pow(x, 1.5)</c> as mlr 6.24.0's amd64 build
/// computes them (its assembly <c>archLog</c>, and <c>archExp</c> on its fused-multiply-add path, as on the processors mlr was measured on),
/// step for step, so stats that use them agree with mlr to the last digit where .NET's own
/// <see cref="Math.Log(double)"/> and <see cref="Math.Exp(double)"/> are one unit in the last place off.
/// </summary>
internal static class GoMath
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

    private const double Log2E = 1.4426950408889634073599246810018920;
    private const double Ln2Upper = 0.69314718055966295651160180568695068359375;
    private const double Ln2Lower = 0.28235290563031577122588448175013436025525412068e-12;
    private const double Overflow = 7.09782712893384e+02;

    // 1/8!, 1/7!, ... 1/2!, 1: the Taylor series of e^r - 1, divided by r.
    private static readonly double[] TaylorCoefficients =
    [
        2.4801587301587301587e-5, 1.9841269841269841270e-4, 1.3888888888888888889e-3, 8.3333333333333333333e-3,
        4.1666666666666666667e-2, 1.6666666666666666667e-1, 0.5, 1.0,
    ];

    /// <summary>The natural logarithm, as Go's amd64 <c>math.Log</c>.</summary>
    /// <param name="x">The number.</param>
    /// <returns>Its logarithm.</returns>
    public static double Log(double x)
    {
        if (x <= 0.0 || !double.IsFinite(x))
        {
            return Math.Log(x);
        }

        long bits = BitConverter.DoubleToInt64Bits(x);
        double f1 = BitConverter.Int64BitsToDouble((bits & 0x000FFFFFFFFFFFFFL) | 0x3FE0000000000000L);
        double k = (int)((bits >> 52) & 0x7FF) - 0x3FE;
        if (f1 < Math.Sqrt(2) / 2)
        {
            k -= 1;
            f1 *= 2;
        }

        double f = f1 - 1;
        double s = f / (2 + f);
        double s2 = s * s;
        double s4 = s2 * s2;
        double t1 = s2 * (L1 + (s4 * (L3 + (s4 * (L5 + (s4 * L7))))));
        double t2 = s4 * (L2 + (s4 * (L4 + (s4 * L6))));
        double r = t1 + t2;
        double hfsq = 0.5 * f * f;
        return (k * Ln2Hi) - ((hfsq - ((s * (hfsq + r)) + (k * Ln2Lo))) - f);
    }

    /// <summary>e to a power, as Go's amd64 <c>math.Exp</c> on a processor with fused multiply-add.</summary>
    /// <param name="x">The power.</param>
    /// <returns>e to the power.</returns>
    public static double Exp(double x)
    {
        if (double.IsNaN(x) || x > Overflow)
        {
            return double.IsNaN(x) ? x : double.PositiveInfinity;
        }

        int exponent = (int)Math.Round(Log2E * x, MidpointRounding.ToEven);
        double k = exponent;
        double reduced = Math.FusedMultiplyAdd(-Ln2Upper, k, x);
        reduced = Math.FusedMultiplyAdd(-Ln2Lower, k, reduced);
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

        return Ldexp(Math.FusedMultiplyAdd(expm1, expm1 + 2.0, 1.0), exponent);
    }

    /// <summary>
    /// Raises to the power 1.5 as Go's <c>math.Pow(x, 1.5)</c> does: <c>Exp(0.5 * Log(x))</c> times
    /// x, rounded once.
    /// </summary>
    /// <param name="value">The base.</param>
    /// <returns>The power: 0 for 0, NaN for a negative base.</returns>
    public static double PowThreeHalves(double value) => value switch
    {
        0.0 => 0.0,
        < 0.0 => double.NaN,
        _ => Exp(0.5 * Log(value)) * value,
    };

    // archExp's own scaling by 2^exponent: in two steps below the normal range, as zero far below it.
    private static double Ldexp(double fraction, int exponent)
    {
        int biased = exponent + 0x3FF;
        if (biased >= 0x7FF)
        {
            return double.PositiveInfinity;
        }

        if (biased > 0)
        {
            return fraction * Math.ScaleB(1.0, exponent);
        }

        return biased < -52 ? 0.0 : fraction * Math.ScaleB(1.0, exponent + 1022) * Math.ScaleB(1.0, -1022);
    }
}
