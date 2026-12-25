namespace Snip.Jq.Builtins.Math.Libm;

/// <summary>
/// C's <c>jn</c> and <c>yn</c>, translated from fdlibm's e_jn.c as FreeBSD's msun keeps it: the recurrence
/// J(i+1, x) = 2i/x · J(i, x) - J(i-1, x), upwards from orders zero and one, or downwards from a continued fraction
/// where going up would lose every digit.
/// </summary>
/// <remarks>
/// Copyright (C) 1993 by Sun Microsystems, Inc. All rights reserved. Developed at SunSoft, a Sun Microsystems, Inc.
/// business. Permission to use, copy, modify, and distribute this software is freely granted, provided that this
/// notice is preserved.
/// </remarks>
internal static class FdlibmBesselAnyOrder
{
    private const double InverseSqrtPi = 5.64189583547756279280e-01;
    private const double TwoToMinus30 = 9.313225746154785e-10;

    /// <summary>From here on (2 to the power 302) x is so much larger than any order that one sine or cosine is the answer.</summary>
    private const double FarBeyondAnyOrder = 8.148143905337944e+90;

    private const double LogOfLargestDouble = 7.09782712893383973096e+02;

    /// <summary>C's <c>jn</c>: the Bessel function of the first kind.</summary>
    /// <param name="n">The order; not <see cref="int.MinValue"/>, whose recurrence C runs past the end of an int.</param>
    /// <param name="x">The argument.</param>
    /// <returns>jn(n, x).</returns>
    public static double Jn(int n, double x) => n < 0 ? JnOfPositiveOrder(-n, -x) : JnOfPositiveOrder(n, x);

    /// <summary>C's <c>yn</c>: the Bessel function of the second kind.</summary>
    /// <param name="n">The order.</param>
    /// <param name="x">The argument.</param>
    /// <returns>yn(n, x).</returns>
    public static double Yn(int n, double x)
    {
        if (double.IsNaN(x) || x < 0)
        {
            return double.NaN;
        }

        double value = YnOfPositiveOrder(n < 0 ? unchecked(-n) : n, x);
        return IsNegatedByItsOrder(n, x) ? -value : value;
    }

    /// <summary>Gets whether Y(n, x) is -Y(-n, x): for the negative odd orders, but at infinity C negates only order -1.</summary>
    private static bool IsNegatedByItsOrder(int n, double x) => n < 0 && int.IsOddInteger(n) && (n == -1 || double.IsFinite(x));

    private static double JnOfPositiveOrder(int n, double x)
    {
        if (n < 2)
        {
            return n == 0 ? FdlibmBessel.J0(x) : FdlibmBessel.J1(x);
        }

        if (double.IsNaN(x))
        {
            return x;
        }

        double value = JnOfMagnitude(n, double.Abs(x));
        return int.IsOddInteger(n) && double.IsNegative(x) ? -value : value;
    }

    private static double YnOfPositiveOrder(int n, double x)
    {
        if (n is 0 or 1)
        {
            return n == 0 ? FdlibmBessel.Y0(x) : FdlibmBessel.Y1(x);
        }

        if (double.IsInfinity(x))
        {
            return 0.0;
        }

        return x >= FarBeyondAnyOrder ? FarOscillation(n + 1, x) : UpwardY(n, x);
    }

    private static double JnOfMagnitude(int n, double x)
    {
        if (x == 0 || double.IsInfinity(x))
        {
            return 0.0;
        }

        if (n <= x)
        {
            return x >= FarBeyondAnyOrder ? FarOscillation(n, x) : UpwardJ(n, x);
        }

        return x < TwoToMinus30 ? FirstTaylorTerm(n, x) : DownwardJ(n, x);
    }

    /// <summary>Gets cos(x - (2n+1)π/4)·√(2/(πx)), which is J(n, x) and, for n + 1, Y(n, x) when x is far beyond n².</summary>
    private static double FarOscillation(int n, double x)
    {
        double s = System.Math.Sin(x);
        double c = System.Math.Cos(x);
        double phase = (n & 3) switch
        {
            0 => c + s,
            1 => -c + s,
            2 => -c - s,
            _ => c - s,
        };
        return InverseSqrtPi * phase / double.Sqrt(x);
    }

    private static double UpwardJ(int n, double x)
    {
        double previous = FdlibmBessel.J0(x);
        double current = FdlibmBessel.J1(x);
        for (int i = 1; i < n; i++)
        {
            (previous, current) = (current, (current * ((double)(i + i) / x)) - previous);
        }

        return current;
    }

    private static double UpwardY(int n, double x)
    {
        double previous = FdlibmBessel.Y0(x);
        double current = FdlibmBessel.Y1(x);
        for (int i = 1; i < n && !double.IsNegativeInfinity(current); i++)
        {
            (previous, current) = (current, ((double)(i + i) / x * current) - previous);
        }

        return current;
    }

    /// <summary>Gets (x/2)ⁿ/n!, which is J(n, x) for a tiny x; 0 for an order that always underflows.</summary>
    private static double FirstTaylorTerm(int n, double x)
    {
        if (n > 33)
        {
            return 0.0;
        }

        double half = x * 0.5;
        double power = half;
        double factorial = 1.0;
        for (int i = 2; i <= n; i++)
        {
            factorial *= i;
            power *= half;
        }

        return power / factorial;
    }

    private static double DownwardJ(int n, double x)
    {
        double ratio = RatioToOrderBelow(n, x);
        double above = ratio;
        double current = 1.0;
        double logOfStart = n * System.Math.Log(double.Abs(2.0 / x * n));
        bool mayOverflow = logOfStart >= LogOfLargestDouble;
        double twiceOrder = 2.0 * (n - 1);
        for (int i = n - 1; i > 0; i--)
        {
            (above, current) = (current, (current * twiceOrder / x) - above);
            twiceOrder -= 2.0;
            if (mayOverflow && current > 1e100)
            {
                above /= current;
                ratio /= current;
                current = 1.0;
            }
        }

        double j0 = FdlibmBessel.J0(x);
        double j1 = FdlibmBessel.J1(x);
        return double.Abs(j0) >= double.Abs(j1) ? ratio * j0 / current : ratio * j1 / above;
    }

    /// <summary>Gets J(n, x)/J(n-1, x) from its continued fraction, with as many terms as a double needs.</summary>
    private static double RatioToOrderBelow(int n, double x)
    {
        double step = 2.0 / x;
        double term = (n + n) / x;
        double before = term;
        term += step;
        double latest = (before * term) - 1.0;
        int terms = 1;
        while (latest < 1.0e9)
        {
            terms++;
            term += step;
            (before, latest) = (latest, (term * latest) - before);
        }

        double ratio = 0.0;
        for (int i = 2 * (n + terms); i >= n + n; i -= 2)
        {
            ratio = 1.0 / ((i / x) - ratio);
        }

        return ratio;
    }
}
