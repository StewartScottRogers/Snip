namespace Snip.Jq.Builtins.Math.Libm;

/// <summary>
/// The Bessel functions of order zero and one from 2 upwards, translated from fdlibm's e_j0.c and e_j1.c as FreeBSD's
/// msun keeps them: a sine and a cosine of x shifted by the order's phase, weighted by P(x) and Q(x) and divided by √(πx).
/// </summary>
/// <remarks>
/// Copyright (C) 1993 by Sun Microsystems, Inc. All rights reserved. Developed at SunSoft, a Sun Microsystems, Inc.
/// business. Permission to use, copy, modify, and distribute this software is freely granted, provided that this
/// notice is preserved.
/// </remarks>
internal static class FdlibmBesselOscillation
{
    private const double InverseSqrtPi = 5.64189583547756279280e-01;

    /// <summary>From here on (2 to the power 129) P(x) is 1 and Q(x) is 0.</summary>
    private const double Plain = 6.805647338418769e+38;

    /// <summary>Gets j0(x).</summary>
    /// <param name="x">A finite double of at least 2.</param>
    /// <returns>The Bessel function of the first kind of order zero.</returns>
    public static double J0(double x)
    {
        (double sine, double cosine) = OrderZeroPhase(x);
        return Combine(x, cosine, -sine, FdlibmBesselCoefficients.OrderZero, -0.125);
    }

    /// <summary>Gets y0(x).</summary>
    /// <param name="x">A finite double of at least 2.</param>
    /// <returns>The Bessel function of the second kind of order zero.</returns>
    public static double Y0(double x)
    {
        (double sine, double cosine) = OrderZeroPhase(x);
        return Combine(x, sine, cosine, FdlibmBesselCoefficients.OrderZero, -0.125);
    }

    /// <summary>Gets j1(x).</summary>
    /// <param name="x">A finite double of at least 2.</param>
    /// <returns>The Bessel function of the first kind of order one.</returns>
    public static double J1(double x)
    {
        (double sine, double cosine) = OrderOnePhase(x);
        return Combine(x, cosine, -sine, FdlibmBesselCoefficients.OrderOne, 0.375);
    }

    /// <summary>Gets y1(x).</summary>
    /// <param name="x">A finite double of at least 2.</param>
    /// <returns>The Bessel function of the second kind of order one.</returns>
    public static double Y1(double x)
    {
        (double sine, double cosine) = OrderOnePhase(x);
        return Combine(x, sine, cosine, FdlibmBesselCoefficients.OrderOne, 0.375);
    }

    /// <summary>Gets √2 times the sine and cosine of x - π/4, the one that would cancel taken from cos(2x).</summary>
    private static (double Sine, double Cosine) OrderZeroPhase(double x)
    {
        double s = System.Math.Sin(x);
        double c = System.Math.Cos(x);
        double sine = s - c;
        double cosine = s + c;
        if (x > double.MaxValue / 2)
        {
            return (sine, cosine);
        }

        double z = -System.Math.Cos(x + x);
        return s * c < 0 ? (sine, z / sine) : (z / cosine, cosine);
    }

    /// <summary>Gets √2 times the sine and cosine of x - 3π/4, the one that would cancel taken from cos(2x).</summary>
    private static (double Sine, double Cosine) OrderOnePhase(double x)
    {
        double s = System.Math.Sin(x);
        double c = System.Math.Cos(x);
        double sine = -s - c;
        double cosine = s - c;
        if (x > double.MaxValue / 2)
        {
            return (sine, cosine);
        }

        double z = System.Math.Cos(x + x);
        return s * c > 0 ? (sine, z / sine) : (z / cosine, cosine);
    }

    private static double Combine(double x, double pWeight, double qWeight, IReadOnlyList<FdlibmBesselCoefficients> ranges, double qConstant)
    {
        if (x > Plain)
        {
            return InverseSqrtPi * pWeight / double.Sqrt(x);
        }

        FdlibmBesselCoefficients range = ranges.First(candidate => x >= candidate.From);
        double z = 1.0 / (x * x);
        double p = 1.0 + (PairwisePolynomial.Evaluate(range.PNumerator, z) / PairwisePolynomial.Evaluate(range.PDenominator, z));
        double q = (qConstant + (PairwisePolynomial.Evaluate(range.QNumerator, z) / PairwisePolynomial.Evaluate(range.QDenominator, z))) / x;
        return InverseSqrtPi * ((p * pWeight) + (q * qWeight)) / double.Sqrt(x);
    }
}
