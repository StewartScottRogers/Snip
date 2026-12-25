namespace Snip.Jq.Builtins.Math.Libm;

/// <summary>
/// C's <c>j0</c>, <c>j1</c>, <c>y0</c> and <c>y1</c>, translated from fdlibm's e_j0.c and e_j1.c as FreeBSD's msun keeps
/// them, with each polynomial summed as <see cref="PairwisePolynomial"/> does, which gives jq-linux-amd64's bits (ADR-0407).
/// </summary>
/// <remarks>
/// Copyright (C) 1993 by Sun Microsystems, Inc. All rights reserved. Developed at SunSoft, a Sun Microsystems, Inc.
/// business. Permission to use, copy, modify, and distribute this software is freely granted, provided that this
/// notice is preserved.
/// </remarks>
internal static class FdlibmBessel
{
    private const double TwoOverPi = 6.36619772367581382433e-01;
    private const double TwoToMinus13 = 1.220703125e-04;
    private const double TwoToMinus27 = 7.450580596923828125e-09;
    private const double TwoToMinus54 = 5.5511151231257827e-17;

    private static readonly double[] J0Numerator =
        [0.0, 1.56249999999999947958e-02, -1.89979294238854721751e-04, 1.82954049532700665670e-06, -4.61832688532103189199e-09];

    private static readonly double[] J0Denominator =
        [1.0, 1.56191029464890010492e-02, 1.16926784663337450260e-04, 5.13546550207318111446e-07, 1.16614003333790000205e-09];

    private static readonly double[] Y0Numerator =
        [
            -7.38042951086872317523e-02, 1.76666452509181115538e-01, -1.38185671945596898896e-02, 3.47453432093683650238e-04,
            -3.81407053724364161125e-06, 1.95590137035022920206e-08, -3.98205194132103398453e-11,
        ];

    private static readonly double[] Y0Denominator =
        [1.0, 1.27304834834123699328e-02, 7.60068627350353253702e-05, 2.59150851840457805467e-07, 4.41110311332675467403e-10];

    private static readonly double[] J1Numerator =
        [0.0, -6.25000000000000000000e-02, 1.40705666955189706048e-03, -1.59955631084035597520e-05, 4.96727999609584448412e-08];

    private static readonly double[] J1Denominator =
        [
            1.0, 1.91537599538363460805e-02, 1.85946785588630915560e-04, 1.17718464042623683263e-06, 5.04636257076217042715e-09,
            1.23542274426137913908e-11,
        ];

    private static readonly double[] Y1Numerator =
        [-1.96057090646238940668e-01, 5.04438716639811282616e-02, -1.91256895875763547298e-03, 2.35252600561610495928e-05, -9.19099158039878874504e-08];

    private static readonly double[] Y1Denominator =
        [
            1.0, 1.99167318236649903973e-02, 2.02552581025135171496e-04, 1.35608801097516229404e-06, 6.22741452364621501295e-09,
            1.66559246207992079114e-11,
        ];

    /// <summary>C's <c>j0</c>: the Bessel function of the first kind of order zero.</summary>
    /// <param name="x">The argument.</param>
    /// <returns>j0(x); 0 for an infinity.</returns>
    public static double J0(double x)
    {
        if (!double.IsFinite(x))
        {
            return 1.0 / (x * x);
        }

        x = double.Abs(x);
        if (x >= 2.0)
        {
            return FdlibmBesselOscillation.J0(x);
        }

        if (x < TwoToMinus13)
        {
            return 1.0 - (x * x / 4.0);
        }

        double z = x * x;
        double ratio = PairwisePolynomial.Evaluate(J0Numerator, z) / PairwisePolynomial.Evaluate(J0Denominator, z);
        double half = x / 2.0;
        return x < 1.0 ? 1.0 + (z * (ratio - 0.25)) : ((1.0 + half) * (1.0 - half)) + (z * ratio);
    }

    /// <summary>C's <c>y0</c>: the Bessel function of the second kind of order zero.</summary>
    /// <param name="x">The argument.</param>
    /// <returns>y0(x); -inf for zero, not a number below it, 0 for +inf.</returns>
    public static double Y0(double x)
    {
        if (!(x > 0.0) || double.IsPositiveInfinity(x))
        {
            return OutsideSecondKind(x);
        }

        if (x >= 2.0)
        {
            return FdlibmBesselOscillation.Y0(x);
        }

        if (x < TwoToMinus27)
        {
            return Y0Numerator[0] + (TwoOverPi * System.Math.Log(x));
        }

        double z = x * x;
        double ratio = PairwisePolynomial.Evaluate(Y0Numerator, z) / PairwisePolynomial.Evaluate(Y0Denominator, z);
        return ratio + (TwoOverPi * (J0(x) * System.Math.Log(x)));
    }

    /// <summary>C's <c>j1</c>: the Bessel function of the first kind of order one.</summary>
    /// <param name="x">The argument.</param>
    /// <returns>j1(x); a zero with the sign of x for an infinity.</returns>
    public static double J1(double x)
    {
        if (!double.IsFinite(x))
        {
            return 1.0 / x;
        }

        double magnitude = double.Abs(x);
        if (magnitude >= 2.0)
        {
            double oscillation = FdlibmBesselOscillation.J1(magnitude);
            return x < 0 ? -oscillation : oscillation;
        }

        if (magnitude < TwoToMinus27)
        {
            return 0.5 * x;
        }

        double z = x * x;
        return (x * 0.5) + (PairwisePolynomial.Evaluate(J1Numerator, z) * x / PairwisePolynomial.Evaluate(J1Denominator, z));
    }

    /// <summary>C's <c>y1</c>: the Bessel function of the second kind of order one.</summary>
    /// <param name="x">The argument.</param>
    /// <returns>y1(x); -inf for zero, not a number below it, 0 for +inf.</returns>
    public static double Y1(double x)
    {
        if (!(x > 0.0) || double.IsPositiveInfinity(x))
        {
            return OutsideSecondKind(x);
        }

        if (x >= 2.0)
        {
            return FdlibmBesselOscillation.Y1(x);
        }

        if (x < TwoToMinus54)
        {
            return -TwoOverPi / x;
        }

        double z = x * x;
        double ratio = PairwisePolynomial.Evaluate(Y1Numerator, z) / PairwisePolynomial.Evaluate(Y1Denominator, z);
        return (x * ratio) + (TwoOverPi * ((J1(x) * System.Math.Log(x)) - (1.0 / x)));
    }

    /// <summary>Gets what y0 and y1 give for an x that is not a finite number above zero.</summary>
    /// <param name="x">Zero, a negative number, an infinity or not a number.</param>
    /// <returns>-inf for zero, 0 for +inf, otherwise not a number.</returns>
    private static double OutsideSecondKind(double x)
    {
        if (x == 0)
        {
            return double.NegativeInfinity;
        }

        return double.IsPositiveInfinity(x) ? 0.0 : double.NaN;
    }
}
