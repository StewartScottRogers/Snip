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
    // By MomentStatistic: how many powers of the values each keeps sums of.
    private static readonly int[] PowersByStatistic = [1, 1, 2, 2, 2, 3, 4];

    // By MomentStatistic: how each finishes.
    private static readonly Func<MomentAccumulator, MillerValue>[] Finishers =
    [
        accumulator => accumulator.sums[0],
        accumulator => accumulator.count == 0 ? MillerValue.Empty : MillerArithmetic.Divide(accumulator.sums[0], MillerValue.FromInt(accumulator.count)),
        accumulator => MillerMoments.FromVariance(MomentStatistic.Variance, accumulator.count, accumulator.Doubles()),
        accumulator => MillerMoments.FromVariance(MomentStatistic.StandardDeviation, accumulator.count, accumulator.Doubles()),
        accumulator => MillerMoments.FromVariance(MomentStatistic.MeanErrorBar, accumulator.count, accumulator.Doubles()),
        accumulator => MillerMoments.Skewness(accumulator.count, accumulator.Doubles()),
        accumulator => MillerMoments.Kurtosis(accumulator.count, accumulator.Doubles()),
    ];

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
    public MillerValue Emit() => Finishers[(int)statistic](this);

    /// <inheritdoc/>
    public void Reset()
    {
        this.count = 0;
        Array.Fill(this.sums, MillerValue.FromInt(0));
    }

    private static MillerValue[] NewSums(MomentStatistic statistic)
    {
        MillerValue[] sums = new MillerValue[PowersByStatistic[(int)statistic]];
        Array.Fill(sums, MillerValue.FromInt(0));
        return sums;
    }

    private double[] Doubles() => [.. this.sums.Select(MillerArithmetic.ToDouble)];
}
