namespace Snip.Miller.Verbs.Stats.Stats1;

/// <summary>The statistics <see cref="MomentAccumulator"/> computes.</summary>
internal enum MomentStatistic
{
    /// <summary><c>sum</c>.</summary>
    Sum,

    /// <summary><c>mean</c>.</summary>
    Mean,

    /// <summary><c>var</c>: the sample variance.</summary>
    Variance,

    /// <summary><c>stddev</c>: the sample standard deviation.</summary>
    StandardDeviation,

    /// <summary><c>meaneb</c>: the error bar of the mean, the square root of the variance over the count.</summary>
    MeanErrorBar,

    /// <summary><c>skewness</c>.</summary>
    Skewness,

    /// <summary><c>kurtosis</c>.</summary>
    Kurtosis,
}
