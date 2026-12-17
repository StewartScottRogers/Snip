namespace Snip.Miller.Dsl.Functions.MathFunctions;

/// <summary>
/// Go's <c>math.Atan2</c>, ported from go1.24.0's <c>src/math/atan2.go</c> (BSD-3-Clause, Copyright 2009 The Go
/// Authors). The BCL's <c>Math.Atan2</c> calls the platform's C library, whose last digit can differ by platform;
/// Go computes it in Go over <see cref="GoArcTangent.Atan"/>, so this gives Miller's answer everywhere.
/// </summary>
internal static class GoAtan2
{
    /// <summary>Go's constant <c>3*Pi/4</c>, rounded once from the exact value as Go's constant arithmetic does.</summary>
    private const double ThreeQuarterPi = 2.35619449019234492884698253745962716;

    /// <summary>Go's <c>math.Atan2</c>: the arctangent of y/x, with the signs of both choosing the quadrant.</summary>
    /// <param name="y">The ordinate.</param>
    /// <param name="x">The abscissa.</param>
    /// <returns>atan2(y, x), with Go's special cases for NaN, zeros and infinities.</returns>
    public static double Atan2(double y, double x)
    {
        if (double.IsNaN(y) || double.IsNaN(x))
        {
            return double.NaN;
        }

        if (y == 0)
        {
            return ZeroOrdinate(y, x);
        }

        if (x == 0)
        {
            return double.CopySign(Math.PI / 2, y);
        }

        return double.IsInfinity(x) ? InfiniteAbscissa(y, x) : FiniteAbscissa(y, x);
    }

    /// <summary>Go's cases for y = ±0: ±0 when x is +0 or positive, ±Pi otherwise.</summary>
    private static double ZeroOrdinate(double y, double x) =>
        double.CopySign(x >= 0 && !double.IsNegative(x) ? 0 : Math.PI, y);

    /// <summary>Go's cases for a finite, nonzero x: ±Pi/2 for y = ±inf, otherwise the quadrant rule.</summary>
    private static double FiniteAbscissa(double y, double x) =>
        double.IsInfinity(y) ? double.CopySign(Math.PI / 2, y) : Quadrant(y, x);

    /// <summary>Go's cases for x = ±inf.</summary>
    private static double InfiniteAbscissa(double y, double x)
    {
        bool infiniteY = double.IsInfinity(y);
        if (double.IsPositiveInfinity(x))
        {
            return double.CopySign(infiniteY ? Math.PI / 4 : 0, y);
        }

        return double.CopySign(infiniteY ? ThreeQuarterPi : Math.PI, y);
    }

    /// <summary>Go's general case: atan(y / x), moved by Pi into x's half-plane when x is negative.</summary>
    private static double Quadrant(double y, double x)
    {
        double q = GoArcTangent.Atan(y / x);
        if (x >= 0)
        {
            return q;
        }

        return q <= 0 ? q + Math.PI : q - Math.PI;
    }
}
