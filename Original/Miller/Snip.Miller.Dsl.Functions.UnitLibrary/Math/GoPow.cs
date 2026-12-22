namespace Snip.Miller.Dsl.Functions.MathFunctions;

/// <summary>
/// Go's <c>math.Pow</c>, ported from go1.26.10's <c>src/math/pow.go</c> (BSD-3-Clause, Copyright 2009 The Go
/// Authors; its special cases are from FreeBSD's <c>e_pow.c</c>), which mlr 6.24.0 is built with. The BCL's
/// <c>Math.Pow</c> calls the platform's C library, whose last digits can differ from Go's.
/// </summary>
internal static class GoPow
{
    private const double TwoToThe63 = 9223372036854775808.0;

    // Past this power of two the result has overflowed or underflowed, whatever is multiplied in after it.
    private const int LargestUsefulExponent = 1 << 12;

    /// <summary>Go's <c>math.Pow</c>: x**y, with Go's answers for zeros, infinities and NaN.</summary>
    /// <param name="x">The base.</param>
    /// <param name="y">The exponent.</param>
    /// <returns>x**y.</returns>
    public static double Pow(double x, double y)
    {
        if (y == 0 || x == 1)
        {
            return 1;
        }

        if (y == 1)
        {
            return x;
        }

        return double.IsNaN(x) || double.IsNaN(y) ? double.NaN : PowerOfNumbers(x, y);
    }

    private static double PowerOfNumbers(double x, double y)
    {
        if (x == 0)
        {
            return PowerOfZero(x, y);
        }

        return double.IsFinite(x) && double.IsFinite(y) ? PowerOfFinite(x, y) : PowerWithInfinity(x, y);
    }

    private static double PowerOfZero(double zero, double y)
    {
        bool keepsSign = double.IsNegative(zero) && double.IsOddInteger(y);
        if (y < 0)
        {
            return keepsSign ? double.NegativeInfinity : double.PositiveInfinity;
        }

        return keepsSign ? zero : 0;
    }

    private static double PowerWithInfinity(double x, double y) =>
        double.IsNegativeInfinity(x) && double.IsFinite(y) ? PowerOfZero(-0.0, -y) : OverflowOrUnderflow(x, y);

    /// <summary>x**y for an infinite x or a y too large to be odd: 1 for a base of -1, otherwise 0 or infinity.</summary>
    private static double OverflowOrUnderflow(double x, double y)
    {
        if (x == -1)
        {
            return 1;
        }

        return (Math.Abs(x) < 1) == (y > 0) ? 0 : double.PositiveInfinity;
    }

    private static double PowerOfFinite(double x, double y)
    {
        if (Math.Abs(y) == 0.5)
        {
            return y > 0 ? Math.Sqrt(x) : 1 / Math.Sqrt(x);
        }

        double whole = Math.Truncate(Math.Abs(y));
        double fraction = Math.Abs(y) - whole;
        if (fraction != 0 && x < 0)
        {
            return double.NaN;
        }

        return whole >= TwoToThe63 ? OverflowOrUnderflow(x, y) : PowerOfParts(x, whole, fraction, y < 0);
    }

    private static double PowerOfParts(double x, double whole, double fraction, bool inverted)
    {
        double fractionalPower = 1;
        if (fraction != 0)
        {
            if (fraction > 0.5)
            {
                fraction--;
                whole++;
            }

            fractionalPower = GoExp.ExpWithNormalResult(fraction * GoLog.LogOfPositive(x));
        }

        (double mantissa, int exponent) = MultiplyByWholePower(fractionalPower, x, (long)whole);
        return inverted ? Math.ScaleB(1 / mantissa, -exponent) : Math.ScaleB(mantissa, exponent);
    }

    /// <summary>Multiplies by x**power by successive squarings, keeping the powers of two apart so nothing overflows.</summary>
    private static (double Mantissa, int Exponent) MultiplyByWholePower(double product, double x, long power)
    {
        int exponent = 0;
        int squareExponent = Math.ILogB(x) + 1;
        double square = Math.ScaleB(x, -squareExponent);
        for (long bits = power; bits != 0; bits >>= 1)
        {
            if (Math.Abs(squareExponent) > LargestUsefulExponent)
            {
                exponent += squareExponent;
                break;
            }

            if ((bits & 1) == 1)
            {
                product *= square;
                exponent += squareExponent;
            }

            square *= square;
            squareExponent <<= 1;
            if (square < 0.5)
            {
                square += square;
                squareExponent--;
            }
        }

        return (product, exponent);
    }
}
