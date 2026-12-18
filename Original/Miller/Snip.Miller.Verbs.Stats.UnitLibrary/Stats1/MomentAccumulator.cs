using Snip.Miller.Records;
using Snip.Miller.Verbs.Stats.Values;

namespace Snip.Miller.Verbs.Stats.Stats1;

/// <summary>
/// stats1's moment statistics: <c>sum</c>, <c>mean</c>, <c>var</c>, <c>stddev</c>, <c>meaneb</c>,
/// <c>skewness</c> and <c>kurtosis</c>. It keeps the count of numeric values and the sums of their
/// powers in Miller's arithmetic (ints stay ints), and finishes as mlr 6.24.0's
/// <c>bifs.BIF_finalize_*</c> do. Values that are not numbers are ignored.
/// </summary>
/// <param name="statistic">Which statistic.</param>
internal sealed class MomentAccumulator(MomentStatistic statistic) : IStats1Accumulator
{
    private readonly MillerValue[] sums = NewSums(statistic);
    private long count;

    /// <inheritdoc/>
    public void Ingest(MillerValue value)
    {
        if (!value.IsNumeric)
        {
            return;
        }

        this.count++;
        MillerValue power = value;
        for (int index = 0; index < this.sums.Length; index++)
        {
            power = index == 0 ? value : MillerArithmetic.Times(value, power);
            this.sums[index] = MillerArithmetic.Plus(this.sums[index], power);
        }
    }

    /// <inheritdoc/>
    public MillerValue Emit() => statistic switch
    {
        MomentStatistic.Sum => this.sums[0],
        MomentStatistic.Mean => this.count == 0 ? MillerValue.Empty : MillerArithmetic.Divide(this.sums[0], MillerValue.FromInt(this.count)),
        MomentStatistic.Skewness => MillerMoments.Skewness(this.count, this.Doubles()),
        MomentStatistic.Kurtosis => MillerMoments.Kurtosis(this.count, this.Doubles()),
        _ => MillerMoments.FromVariance(statistic, this.count, this.Doubles()),
    };

    /// <inheritdoc/>
    public void Reset()
    {
        this.count = 0;
        Array.Fill(this.sums, MillerValue.FromInt(0));
    }

    private static MillerValue[] NewSums(MomentStatistic statistic)
    {
        int powers = statistic switch
        {
            MomentStatistic.Sum or MomentStatistic.Mean => 1,
            MomentStatistic.Skewness => 3,
            MomentStatistic.Kurtosis => 4,
            _ => 2,
        };
        MillerValue[] sums = new MillerValue[powers];
        Array.Fill(sums, MillerValue.FromInt(0));
        return sums;
    }

    private double[] Doubles() => [.. this.sums.Select(MillerArithmetic.ToDouble)];
}
