using Snip.Miller.Dsl.Functions.MathFunctions.GoTrigonometry;

namespace Snip.Miller.Dsl.Functions.MathFunctions;

/// <summary>Miller's <c>lib.Qnorm</c> and <c>lib.Invqnorm</c>, ported from v6.24.0's <c>pkg/lib/mlrmath.go</c>.</summary>
internal static class NormalDistribution
{
    /// <summary>Miller's <c>INVQNORM_TOL</c>: Newton's method stops once qnorm of the estimate is this close.</summary>
    private const double Tolerance = 1e-9;

    /// <summary>Miller's <c>INVQNORM_MAXITER</c>.</summary>
    private const int MaximumIterations = 30;

    /// <summary>Go's <c>math.Sqrt2</c>.</summary>
    private const double Sqrt2 = 1.41421356237309504880168872420969807856967187537694807317667974;

    /// <summary>Go's constant <c>math.Sqrt2 * math.SqrtPi</c>, which Go folds exactly before rounding.</summary>
    private const double SqrtTwoPi = 2.50662827463100050241576528481104525300698674060993831662992357;

    /// <summary>The normal cumulative distribution function, <c>0.5 * erfc(-x / sqrt 2)</c>.</summary>
    /// <param name="x">The argument.</param>
    /// <returns>The probability that a standard normal variable is at most <paramref name="x"/>.</returns>
    public static double Qnorm(double x) => 0.5 * GoErrorFunctions.Erfc(-x / Sqrt2);

    /// <summary>
    /// The inverse of <see cref="Qnorm"/> by Newton's method from <c>x - 0.5</c>, and 0 outside (0, 1).
    /// Miller exits with an internal error past 30 iterations; snip stops there with its estimate.
    /// </summary>
    /// <param name="x">A probability.</param>
    /// <returns>The argument at which <see cref="Qnorm"/> gives <paramref name="x"/>.</returns>
    public static double Invqnorm(double x)
    {
        if (x <= 0.0 || x >= 1.0)
        {
            return 0.0;
        }

        double y = x - 0.5;
        double back = Qnorm(y);

        // At most Miller's 30 steps past the first: TakeWhile stops at convergence without a branch no input reaches.
        foreach (int unused in Enumerable.Range(0, MaximumIterations + 1).TakeWhile(_ => Math.Abs(x - back) >= Tolerance))
        {
            double slope = SqrtTwoPi * GoExp.Exp(y * y / 2.0);
            y += slope * (x - back);
            back = Qnorm(y);
        }

        return y;
    }
}
