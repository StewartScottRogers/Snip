namespace Snip.Miller.Dsl.Functions.MathFunctions.GoTrigonometry;

/// <summary>
/// Go's <c>math.Sin</c> and <c>math.Cos</c>, ported from go1.24.0's <c>src/math/sin.go</c> (BSD-3-Clause, Copyright
/// The Go Authors, from the Cephes Math Library, Copyright 1984, 1987, 1989, 1992 by Stephen L. Moshier, which "may
/// be used freely"). The BCL's <c>Math.Sin</c> and <c>Math.Cos</c> call the platform's C library, whose last digit
/// differs from Go's on some angles; these give Miller's answer everywhere.
/// </summary>
internal static class GoSineCosine
{
    /// <summary>Go's <c>math.Sin</c>: the sine of an angle in radians.</summary>
    /// <param name="x">The angle.</param>
    /// <returns>sin(x); ±0 for ±0, NaN for NaN and the infinities.</returns>
    public static double Sin(double x)
    {
        if (x == 0)
        {
            return x;
        }

        if (!double.IsFinite(x))
        {
            return double.NaN;
        }

        (int octant, double remainder) = GoPiOverFourReduction.Reduce(Math.Abs(x));
        double magnitude = (octant & 2) != 0 ? CosineSeries(remainder) : SineSeries(remainder);
        return (octant > 3) != (x < 0) ? -magnitude : magnitude;
    }

    /// <summary>Go's <c>math.Cos</c>: the cosine of an angle in radians.</summary>
    /// <param name="x">The angle.</param>
    /// <returns>cos(x); NaN for NaN and the infinities.</returns>
    public static double Cos(double x)
    {
        if (!double.IsFinite(x))
        {
            return double.NaN;
        }

        (int octant, double remainder) = GoPiOverFourReduction.Reduce(Math.Abs(x));
        double magnitude = (octant & 2) != 0 ? SineSeries(remainder) : CosineSeries(remainder);
        return octant is 2 or 4 ? -magnitude : magnitude;
    }

    private static double SineSeries(double z)
    {
        double zz = z * z;
        double series = (1.58962301576546568060e-10 * zz) + -2.50507477628578072866e-8;
        series = (series * zz) + 2.75573136213857245213e-6;
        series = (series * zz) + -1.98412698295895385996e-4;
        series = (series * zz) + 8.33333333332211858878e-3;
        series = (series * zz) + -1.66666666666666307295e-1;
        return z + (z * zz * series);
    }

    private static double CosineSeries(double z)
    {
        double zz = z * z;
        double series = (-1.13585365213876817300e-11 * zz) + 2.08757008419747316778e-9;
        series = (series * zz) + -2.75573141792967388112e-7;
        series = (series * zz) + 2.48015872888517045348e-5;
        series = (series * zz) + -1.38888888888730564116e-3;
        series = (series * zz) + 4.16666666666665929218e-2;
        return 1.0 - (0.5 * zz) + (zz * zz * series);
    }
}
