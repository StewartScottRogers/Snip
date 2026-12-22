using Snip.Miller.Dsl.Functions.MathFunctions;
using Snip.Miller.Dsl.Functions.MathFunctions.GoTrigonometry;

namespace Snip.Miller.Dsl.Functions.ArithmeticFunctions;

/// <summary>
/// Go's <c>math.Pow</c>, ported from go1.24.0's <c>src/math/pow.go</c> (BSD-3-Clause, Copyright 2009 The Go
/// Authors), with <see cref="GoLog"/> and <see cref="GoExp"/> for a fractional power as in mlr 6.24.0's amd64 build.
/// The BCL's <c>Math.Pow</c> calls the platform's C library, whose last digits differ from Go's repeated squaring
/// (it gives 2.5937424601000023 where Go's 1.1**10 gives 2.593742460100002).
/// </summary>
internal static class GoPower
{
    private const double TwoToThe63 = 9223372036854775808.0;

    // Past this power of two the result can only overflow or underflow.
    private const int LargestUsefulExponent = 1 << 12;

    /// <summary>Go's <c>math.Pow</c>: x to the power y.</summary>
    /// <param name="x">The base.</param>
    /// <param name="y">The exponent.</param>
    /// <returns>x**y; 1 for any x to the power 0 and for 1 to any power, even NaN; NaN for a negative finite x to a fractional power.</returns>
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

        return double.IsNaN(x) || double.IsNaN(y) ? double.NaN : PowerOfNumber(x, y);
    }

    /// <summary>Go's cases for an x and a y that are numbers, y not 0.</summary>
    private static double PowerOfNumber(double x, double y)
    {
        if (x == 0)
        {
            return PowerOfZero(x, y);
        }

        // An exponent of 2**63 or more is an even whole number, and acts as an infinite one does.
        return Math.Abs(y) >= TwoToThe63 ? PowerToHugeExponent(x, y) : PowerToOrdinaryExponent(x, y);
    }

    /// <summary>±0 to a power that is not 0: 0 or +inf, which keep the sign of -0 only when y is an odd whole number.</summary>
    private static double PowerOfZero(double x, double y)
    {
        double magnitude = y < 0 ? double.PositiveInfinity : 0;
        return IsOddWholeNumber(y) ? double.CopySign(magnitude, x) : magnitude;
    }

    private static bool IsOddWholeNumber(double value) => Math.Abs(value % 2) == 1;

    private static double PowerToHugeExponent(double x, double y)
    {
        if (x == -1)
        {
            return 1;
        }

        return (Math.Abs(x) < 1) == (y > 0) ? 0 : double.PositiveInfinity;
    }

    private static double PowerToOrdinaryExponent(double x, double y)
    {
        if (double.IsInfinity(x))
        {
            // 1/x is ±0 with the sign of x, so -inf**y is -0**-y, as in Go.
            return PowerOfZero(1 / x, -y);
        }

        return y switch
        {
            0.5 => Math.Sqrt(x),
            -0.5 => 1 / Math.Sqrt(x),
            _ when x < 0 && y != Math.Truncate(y) => double.NaN,
            _ => PowerOfFinite(x, y),
        };
    }

    /// <summary>
    /// Go's general case: x to the fractional part of |y| through Exp and Log, times x to its whole part by repeated
    /// squaring, with the powers of two kept apart; a negative y inverts the result.
    /// </summary>
    private static double PowerOfFinite(double x, double y)
    {
        double whole = Math.Truncate(Math.Abs(y));
        double fraction = Math.Abs(y) - whole;
        if (fraction > 0.5)
        {
            fraction--;
            whole++;
        }

        // A subnormal x is not normalized before its log: mlr's assembly Log does not either, and 1e-310**0.3 shows it.
        double start = fraction == 0 ? 1 : GoExp.Exp(fraction * GoLog.LogOfPositiveNormal(x));
        (double mantissa, int exponent) = MultiplyByWholePower(start, x, (long)whole);
        return y < 0 ? Math.ScaleB(1 / mantissa, -exponent) : Math.ScaleB(mantissa, exponent);
    }

    /// <summary>Multiplies <paramref name="start"/> by x**power, giving the result as mantissa * 2**exponent.</summary>
    private static (double Mantissa, int Exponent) MultiplyByWholePower(double start, double x, long power)
    {
        double mantissa = start;
        int exponent = 0;

        // Go's Frexp: x = square * 2**squareExponent with 0.5 <= |square| < 1.
        int squareExponent = Math.ILogB(x) + 1;
        double square = Math.ScaleB(x, -squareExponent);
        for (long bits = power; bits != 0; bits >>= 1)
        {
            if (Math.Abs(squareExponent) > LargestUsefulExponent)
            {
                return (mantissa, exponent + squareExponent);
            }

            if ((bits & 1) == 1)
            {
                mantissa *= square;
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

        return (mantissa, exponent);
    }
}
