namespace Snip.Jq.Builtins.Math.Libm;

/// <summary>
/// The C math functions whose results IEEE 754 and C99 fix exactly, so every C library gives the same bits: rounding
/// to an integer, the minimum, maximum and positive difference, the next representable value, scaling by a power of
/// two and taking a double apart. Where C leaves a result open, these give glibc's.
/// </summary>
internal static class CFloatingPoint
{
    /// <summary>C's <c>rint</c> and <c>nearbyint</c>: x rounded to an integer, halves to even.</summary>
    /// <param name="x">The double.</param>
    /// <returns>The integer, keeping the sign of zero.</returns>
    public static double RoundHalfToEven(double x) => double.Round(x, MidpointRounding.ToEven);

    /// <summary>C's <c>round</c>: x rounded to an integer, halves away from zero.</summary>
    /// <param name="x">The double.</param>
    /// <returns>The integer, keeping the sign of zero.</returns>
    public static double RoundHalfAwayFromZero(double x) => double.Round(x, MidpointRounding.AwayFromZero);

    /// <summary>C's <c>fmin</c>: the smaller of two doubles, the other when one is not a number, the first when they are equal.</summary>
    /// <param name="x">The first double.</param>
    /// <param name="y">The second double.</param>
    /// <returns>The minimum.</returns>
    public static double Minimum(double x, double y) => double.IsNaN(x) || y < x ? y : x;

    /// <summary>C's <c>fmax</c>: the larger of two doubles, the other when one is not a number, the first when they are equal.</summary>
    /// <param name="x">The first double.</param>
    /// <param name="y">The second double.</param>
    /// <returns>The maximum.</returns>
    public static double Maximum(double x, double y) => double.IsNaN(x) || y > x ? y : x;

    /// <summary>C's <c>fdim</c>: x - y when x is greater, otherwise +0; not a number when either is.</summary>
    /// <param name="x">The first double.</param>
    /// <param name="y">The second double.</param>
    /// <returns>The positive difference.</returns>
    public static double PositiveDifference(double x, double y)
    {
        if (double.IsNaN(x) || double.IsNaN(y))
        {
            return x + y;
        }

        return x > y ? x - y : 0.0;
    }

    /// <summary>C's <c>nextafter</c> and <c>nexttoward</c>: the double next to x in the direction of y, or y when they are equal.</summary>
    /// <param name="x">The double to step from.</param>
    /// <param name="y">The direction.</param>
    /// <returns>The neighbour.</returns>
    public static double NextAfter(double x, double y)
    {
        if (double.IsNaN(x) || double.IsNaN(y))
        {
            return x + y;
        }

        if (x == y)
        {
            return y;
        }

        return x < y ? double.BitIncrement(x) : double.BitDecrement(x);
    }

    /// <summary>C's <c>fmod</c>: the remainder of x divided by y, the quotient truncated, exactly.</summary>
    /// <param name="x">The dividend.</param>
    /// <param name="y">The divisor.</param>
    /// <returns>The remainder, with the sign of x.</returns>
    public static double TruncatedRemainder(double x, double y) => x % y;

    /// <summary>C's <c>logb</c>: the unbiased exponent of x as a double; -inf for zero, +inf for an infinity.</summary>
    /// <param name="x">The double.</param>
    /// <returns>The exponent.</returns>
    public static double Exponent(double x)
    {
        if (x == 0)
        {
            return double.NegativeInfinity;
        }

        return double.IsFinite(x) ? double.ILogB(x) : x * x;
    }

    /// <summary>glibc's <c>significand</c>: x scaled by a power of two into [1, 2); zero, an infinity and not a number as they are.</summary>
    /// <param name="x">The double.</param>
    /// <returns>The significand, with the sign of x.</returns>
    public static double Significand(double x) => x == 0 || !double.IsFinite(x) ? x : double.ScaleB(x, -double.ILogB(x));

    /// <summary>C's <c>frexp</c>: x as a fraction in [0.5, 1) and a power of two.</summary>
    /// <param name="x">The double.</param>
    /// <param name="nonFiniteExponent">The exponent the C library stores for an infinity or not a number.</param>
    /// <returns>The fraction, with the sign of x, and the exponent; zero, an infinity and not a number as they are.</returns>
    public static (double Fraction, double Exponent) SplitExponent(double x, int nonFiniteExponent)
    {
        if (x == 0)
        {
            return (x, 0);
        }

        if (!double.IsFinite(x))
        {
            return (x, nonFiniteExponent);
        }

        int exponent = double.ILogB(x) + 1;
        return (double.ScaleB(x, -exponent), exponent);
    }

    /// <summary>C's <c>modf</c>: x as a fraction and an integer, both with the sign of x.</summary>
    /// <param name="x">The double.</param>
    /// <returns>The fractional part, then the integral part.</returns>
    public static (double Fraction, double Integer) SplitInteger(double x)
    {
        double integer = double.Truncate(x);
        double fraction = double.IsInfinity(x) ? 0.0 : x - integer;
        return (double.CopySign(fraction, x), integer);
    }

    /// <summary>
    /// glibc's <c>scalb</c>: x times two to the power y, where y must be an integer; not a number for a fractional y,
    /// and an exponent beyond ±65000 taken as ±65000.
    /// </summary>
    /// <param name="x">The double.</param>
    /// <param name="y">The power of two.</param>
    /// <returns>The scaled double.</returns>
    public static double ScaleByDouble(double x, double y)
    {
        if (double.IsNaN(x) || double.IsNaN(y))
        {
            return x * y;
        }

        if (double.IsInfinity(y))
        {
            return InfiniteExponent(x, y);
        }

        if (double.Abs(y) < 2147483648.0 && double.Truncate(y) == y)
        {
            return double.ScaleB(x, (int)y);
        }

        return ScaleByInvalidExponent(x, y);
    }

    private static double InfiniteExponent(double x, double y)
    {
        if (y > 0)
        {
            return x * y;
        }

        return x == 0 ? x : x / -y;
    }

    private static double ScaleByInvalidExponent(double x, double y)
    {
        if (double.Round(y, MidpointRounding.ToEven) != y)
        {
            return double.NaN;
        }

        return double.ScaleB(x, y > 65000.0 ? 65000 : -65000);
    }
}
