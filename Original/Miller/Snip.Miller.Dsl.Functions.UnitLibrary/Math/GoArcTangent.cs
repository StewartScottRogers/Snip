namespace Snip.Miller.Dsl.Functions.MathFunctions;

/// <summary>
/// Go's <c>math.Atan</c>, <c>math.Asin</c> and <c>math.Acos</c>, ported from go1.24.0's <c>src/math/atan.go</c>
/// and <c>src/math/asin.go</c> (BSD-3-Clause, Copyright 2009 The Go Authors; <c>atan.go</c> is from the Cephes
/// Math Library Release 2.8, Copyright 1984, 1987, 1989, 1992, 2000 by Stephen L. Moshier, "may be used freely").
/// The BCL's <c>Math.Asin</c> and <c>Math.Atan</c> call the platform's C library, whose last digit differs by
/// platform (macOS differs from mlr in the last digit of asin(0.5) and atan(-0.5)); Go computes all three in Go on amd64, so these give
/// Miller's answer everywhere.
/// </summary>
internal static class GoArcTangent
{
    private const double P0 = -8.750608600031904122785e-01;
    private const double P1 = -1.615753718733365076637e+01;
    private const double P2 = -7.500855792314704667340e+01;
    private const double P3 = -1.228866684490136173410e+02;
    private const double P4 = -6.485021904942025371773e+01;
    private const double Q0 = +2.485846490142306297962e+01;
    private const double Q1 = +1.650270098316988542046e+02;
    private const double Q2 = +4.328810604912902668951e+02;
    private const double Q3 = +4.853903996359136964868e+02;
    private const double Q4 = +1.945506571482613964425e+02;
    private const double Morebits = 6.123233995736765886130e-17;
    private const double Tan3Pio8 = 2.41421356237309504880;
    private const double HalfPi = Math.PI / 2;

    /// <summary>Go's <c>math.Atan</c>: the arctangent of x, in radians.</summary>
    /// <param name="x">The argument.</param>
    /// <returns>atan(x); ±0 for ±0, ±Pi/2 for ±inf, NaN for NaN.</returns>
    public static double Atan(double x)
    {
        if (x == 0)
        {
            return x;
        }

        return x > 0 ? Satan(x) : -Satan(-x);
    }

    /// <summary>Go's <c>math.Asin</c>: the arcsine of x, in radians.</summary>
    /// <param name="x">The argument.</param>
    /// <returns>asin(x); ±0 for ±0, NaN outside [-1, 1] and for NaN.</returns>
    public static double Asin(double x)
    {
        if (x == 0)
        {
            return x;
        }

        bool negative = x < 0;
        double magnitude = negative ? -x : x;
        if (magnitude > 1)
        {
            return double.NaN;
        }

        double result = AsinOfMagnitude(magnitude);
        return negative ? -result : result;
    }

    /// <summary>Go's <c>math.Acos</c>: Pi/2 - asin(x).</summary>
    /// <param name="x">The argument.</param>
    /// <returns>acos(x); NaN outside [-1, 1] and for NaN.</returns>
    public static double Acos(double x) => HalfPi - Asin(x);

    /// <summary>Go's <c>asin</c> for 0 &lt; x &lt;= 1 (or NaN): through <c>satan</c> of sqrt(1 - x*x).</summary>
    private static double AsinOfMagnitude(double x)
    {
        double temp = Math.Sqrt(1 - (x * x));
        return x > 0.7 ? HalfPi - Satan(temp / x) : Satan(x / temp);
    }

    /// <summary>Go's <c>satan</c>: reduces a positive x to [0, 0.66] and calls <see cref="Xatan"/>.</summary>
    private static double Satan(double x)
    {
        if (x <= 0.66)
        {
            return Xatan(x);
        }

        if (x > Tan3Pio8)
        {
            return HalfPi - Xatan(1 / x) + Morebits;
        }

        return (Math.PI / 4) + Xatan((x - 1) / (x + 1)) + (0.5 * Morebits);
    }

    /// <summary>Go's <c>xatan</c>: Cephes' rational series, valid in [0, 0.66].</summary>
    private static double Xatan(double x)
    {
        double z = x * x;
        z = z * ((((((((P0 * z) + P1) * z) + P2) * z) + P3) * z) + P4) / (((((((((z + Q0) * z) + Q1) * z) + Q2) * z) + Q3) * z) + Q4);
        return (x * z) + x;
    }
}
