using Snip.Miller.Verbs.Stats.Values;

using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Stats.Stats1;

/// <summary>
/// Finishes moment statistics from a count and power sums as mlr 6.24.0's
/// <c>bifs.BIF_finalize_variance</c>, <c>_stddev</c>, <c>_mean_eb</c>, <c>_skewness</c> and
/// <c>_kurtosis</c> do, in the same order of floating-point operations so the digits match.
/// </summary>
internal static class MillerMoments
{
    /// <summary>Finishes <c>var</c>, <c>stddev</c> or <c>meaneb</c>.</summary>
    /// <param name="statistic">Which of the three.</param>
    /// <param name="count">The count of values.</param>
    /// <param name="sums">The sum and the sum of squares.</param>
    /// <returns>The statistic, or empty for fewer than two values.</returns>
    public static MillerValue FromVariance(MomentStatistic statistic, long count, double[] sums)
    {
        if (count < 2)
        {
            return MillerValue.Empty;
        }

        double variance = Variance(count, sums[0], sums[1]);
        return statistic switch
        {
            MomentStatistic.Variance => MillerValue.FromFloat(variance),
            MomentStatistic.StandardDeviation => MillerValue.FromFloat(Math.Sqrt(variance)),
            _ => MillerValue.FromFloat(Math.Sqrt(variance / count)),
        };
    }

    /// <summary>Gives the sample variance as Miller's <c>lib.GetVar</c>, with round-off below zero clamped to zero.</summary>
    /// <param name="count">The count of values.</param>
    /// <param name="sum">The sum.</param>
    /// <param name="sumOfSquares">The sum of squares.</param>
    /// <returns>The variance.</returns>
    public static double Variance(long count, double sum, double sumOfSquares)
    {
        double n = count;
        double mean = sum / n;
        double numerator = sumOfSquares - (mean * ((2.0 * sum) - (n * mean)));
        if (numerator < 0.0)
        {
            numerator = 0.0;
        }

        return numerator / (n - 1);
    }

    /// <summary>Finishes <c>skewness</c>.</summary>
    /// <param name="count">The count of values.</param>
    /// <param name="sums">The sums of the first three powers.</param>
    /// <returns>The skewness, or empty for fewer than two values.</returns>
    public static MillerValue Skewness(long count, double[] sums)
    {
        if (count < 2)
        {
            return MillerValue.Empty;
        }

        double n = count;
        double mean = sums[0] / n;
        double numerator = sums[2] - (mean * ((3.0 * sums[1]) - (2.0 * n * mean * mean)));
        numerator /= n;
        double denominator = (sums[1] - (n * mean * mean)) / (n - 1.0);
        return MillerValue.FromFloat(numerator / GoMath.PowThreeHalves(denominator));
    }

    /// <summary>Finishes <c>kurtosis</c>.</summary>
    /// <param name="count">The count of values.</param>
    /// <param name="sums">The sums of the first four powers.</param>
    /// <returns>The excess kurtosis, or empty for fewer than two values.</returns>
    public static MillerValue Kurtosis(long count, double[] sums)
    {
        if (count < 2)
        {
            return MillerValue.Empty;
        }

        double n = count;
        double mean = sums[0] / n;
        double numerator = sums[3] - (mean * ((4.0 * sums[2]) - (mean * ((6.0 * sums[1]) - (3.0 * n * mean * mean)))));
        numerator /= n;
        double denominator = (sums[1] - (n * mean * mean)) / n;
        denominator *= denominator;
        return MillerValue.FromFloat((numerator / denominator) - 3.0);
    }
}
