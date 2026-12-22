namespace Snip.Miller.Dsl.Functions.MathFunctions.GoTrigonometry;

/// <summary>
/// Go's <c>math.Tan</c>, ported from go1.24.0's <c>src/math/tan.go</c> (BSD-3-Clause, Copyright The Go Authors, from
/// the Cephes Math Library, Copyright 1984, 1987, 1989, 1992 by Stephen L. Moshier, which "may be used freely"). The
/// BCL's <c>Math.Tan</c> calls the platform's C library, which differs from Go in the last digit (Windows gives
/// 1.5574077246549023 for tan(1), mlr 1.557407724654902).
/// </summary>
internal static class GoTangent
{
    /// <summary>Go's <c>math.Tan</c>: the tangent of an angle in radians.</summary>
    /// <param name="x">The angle.</param>
    /// <returns>tan(x); ±0 for ±0, NaN for NaN and the infinities.</returns>
    public static double Tan(double x)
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
        double tangent = NearZero(remainder);
        if ((octant & 2) != 0)
        {
            tangent = -1 / tangent;
        }

        return x < 0 ? -tangent : tangent;
    }

    /// <summary>Go's rational approximation between -Pi/4 and Pi/4; the angle itself when its square is at most 1e-14.</summary>
    private static double NearZero(double z)
    {
        double zz = z * z;
        if (zz <= 1e-14)
        {
            return z;
        }

        double numerator = (((-1.30936939181383777646e4 * zz) + 1.15351664838587416140e6) * zz) + -1.79565251976484877988e7;
        double denominator = ((zz + 1.36812963470692954678e4) * zz) + -1.32089234440210967447e6;
        denominator = (denominator * zz) + 2.50083801823357915839e7;
        denominator = (denominator * zz) + -5.38695755929454629881e7;
        return z + (z * (zz * numerator / denominator));
    }
}
