namespace Snip.Jq.Builtins.Math.Libm;

/// <summary>
/// Sums a polynomial as jq-linux-amd64's Bessel functions do: neighbouring terms in pairs, the pairs from the lowest power
/// up, (c0 + z·c1) + z²·(c2 + z·c3) + z⁴·(c4 + z·c5) + z⁶·c6, each operation rounded by itself. The order was found by
/// measuring jq's answers (ADR-0407); fdlibm's own nested order rounds differently on some arguments.
/// </summary>
internal static class PairwisePolynomial
{
    /// <summary>Gets the value of a polynomial.</summary>
    /// <param name="coefficients">At least two coefficients, lowest power first.</param>
    /// <param name="z">The variable.</param>
    /// <returns>The sum.</returns>
    public static double Evaluate(ReadOnlySpan<double> coefficients, double z)
    {
        double square = z * z;
        double power = square;
        double sum = coefficients[0] + (z * coefficients[1]);
        for (int i = 2; i < coefficients.Length; i += 2)
        {
            double pair = i + 1 < coefficients.Length ? coefficients[i] + (z * coefficients[i + 1]) : coefficients[i];
            sum += power * pair;
            power *= square;
        }

        return sum;
    }
}
