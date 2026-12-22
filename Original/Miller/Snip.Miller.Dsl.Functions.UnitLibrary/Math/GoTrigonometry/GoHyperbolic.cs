namespace Snip.Miller.Dsl.Functions.MathFunctions.GoTrigonometry;

/// <summary>
/// Go's <c>math.Sinh</c>, <c>math.Cosh</c> and <c>math.Tanh</c>, ported from go1.24.0's <c>src/math/sinh.go</c> and
/// <c>tanh.go</c> (BSD-3-Clause, Copyright The Go Authors; <c>tanh.go</c> is from the Cephes Math Library, Copyright
/// 1984, 1987, 1989, 1992 by Stephen L. Moshier, which "may be used freely") over <see cref="GoExp"/>. The BCL's
/// functions call the platform's C library, whose last digit differs from Go's on some arguments.
/// </summary>
internal static class GoHyperbolic
{
    /// <summary>Above this, e**-x no longer changes the last digit of sinh and cosh.</summary>
    private const double ExponentialOnly = 21;

    /// <summary>Half of log(2**127): above this, Go's tanh is ±1.</summary>
    private const double TanhIsOne = 0.5 * 8.8029691931113054295988e+01;

    /// <summary>Go's <c>math.Sinh</c>: the hyperbolic sine of x.</summary>
    /// <param name="x">The argument.</param>
    /// <returns>sinh(x); x itself for ±0, the infinities and NaN.</returns>
    public static double Sinh(double x) => double.CopySign(SinhOfMagnitude(Math.Abs(x)), x);

    /// <summary>Go's <c>math.Cosh</c>: the hyperbolic cosine of x.</summary>
    /// <param name="x">The argument.</param>
    /// <returns>cosh(x); +inf for the infinities, NaN for NaN.</returns>
    public static double Cosh(double x)
    {
        double exponential = GoExp.Exp(Math.Abs(x));
        return Math.Abs(x) > ExponentialOnly ? exponential * 0.5 : (exponential + (1 / exponential)) * 0.5;
    }

    /// <summary>Go's <c>math.Tanh</c>: the hyperbolic tangent of x.</summary>
    /// <param name="x">The argument.</param>
    /// <returns>tanh(x); ±0 for ±0, ±1 for the infinities, NaN for NaN.</returns>
    public static double Tanh(double x)
    {
        double magnitude = Math.Abs(x);
        if (magnitude > TanhIsOne)
        {
            return Math.Sign(x);
        }

        if (magnitude >= 0.625)
        {
            return double.CopySign(1 - (2 / (GoExp.Exp(2 * magnitude) + 1)), x);
        }

        return x == 0 ? x : TanhNearZero(x);
    }

    private static double SinhOfMagnitude(double x)
    {
        if (x > ExponentialOnly)
        {
            return GoExp.Exp(x) * 0.5;
        }

        if (x > 0.5)
        {
            double exponential = GoExp.Exp(x);
            return (exponential - (1 / exponential)) * 0.5;
        }

        // The coefficients are #2029 from Hart & Cheney.
        double square = x * x;
        double numerator = (-0.2630563213397497062819489e+2 * square) + -0.2894211355989563807284660366e+4;
        numerator = (numerator * square) + -0.8991272022039509355398013511e+5;
        numerator = ((numerator * square) + -0.6307673640497716991184787251e+6) * x;
        double denominator = ((square + -0.173678953558233699533450911e+3) * square) + 0.1521517378790019070696485176e+5;
        return numerator / ((denominator * square) + -0.6307673640497716991212077277e+6);
    }

    private static double TanhNearZero(double x)
    {
        double square = x * x;
        double numerator = (((-9.64399179425052238628e-1 * square) + -9.92877231001918586564e1) * square) + -1.61468768441708447952e3;
        double denominator = ((square + 1.12811678491632931402e2) * square) + 2.23548839060100448583e3;
        denominator = (denominator * square) + 4.84406305325125486048e3;
        return x + (x * square * numerator / denominator);
    }
}
