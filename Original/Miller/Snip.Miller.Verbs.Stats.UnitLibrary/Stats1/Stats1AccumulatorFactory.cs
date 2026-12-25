using Snip.Miller.Verbs.Stats.Values;

namespace Snip.Miller.Verbs.Stats.Stats1;

/// <summary>
/// Makes stats1 accumulators by name as mlr 6.24.0's <c>utils.Stats1AccumulatorFactory</c>: the
/// fixed names, <c>median</c>, and <c>p{n}</c> for n from 0 to 100. Percentiles of one value field
/// in one group share a keeper.
/// </summary>
internal sealed class Stats1AccumulatorFactory
{
    private static readonly Dictionary<string, Func<IStats1Accumulator>> FixedAccumulators = new(StringComparer.Ordinal)
    {
        ["count"] = () => new CountAccumulator(),
        ["null_count"] = () => new NullCountAccumulator(),
        ["distinct_count"] = () => new DistinctCountAccumulator(),
        ["mode"] = () => new ModeAccumulator(findLeastFrequent: false),
        ["antimode"] = () => new ModeAccumulator(findLeastFrequent: true),
        ["sum"] = () => new MomentAccumulator(MomentStatistic.Sum),
        ["mean"] = () => new MomentAccumulator(MomentStatistic.Mean),
        ["mad"] = () => new MeanAbsoluteDeviationAccumulator(),
        ["var"] = () => new MomentAccumulator(MomentStatistic.Variance),
        ["stddev"] = () => new MomentAccumulator(MomentStatistic.StandardDeviation),
        ["meaneb"] = () => new MomentAccumulator(MomentStatistic.MeanErrorBar),
        ["skewness"] = () => new MomentAccumulator(MomentStatistic.Skewness),
        ["kurtosis"] = () => new MomentAccumulator(MomentStatistic.Kurtosis),
        ["min"] = () => new ExtremeAccumulator(findMaximum: false, ofLengths: false),
        ["max"] = () => new ExtremeAccumulator(findMaximum: true, ofLengths: false),
        ["minlen"] = () => new ExtremeAccumulator(findMaximum: false, ofLengths: true),
        ["maxlen"] = () => new ExtremeAccumulator(findMaximum: true, ofLengths: true),
    };

    private readonly Dictionary<(string ValueFieldName, string GroupingKey), PercentileKeeper> percentileKeepers = [];

    /// <summary>Tells whether mlr knows an accumulator name.</summary>
    /// <param name="accumulatorName">The name.</param>
    /// <returns><see langword="true"/> for a fixed name, <c>median</c> or a percentile.</returns>
    public static bool IsKnown(string accumulatorName) =>
        FixedAccumulators.ContainsKey(accumulatorName) || TryGetPercentile(accumulatorName, out _);

    /// <summary>Forgets the shared percentile keepers, as merge-fields does for each record when collapsing.</summary>
    public void Reset() => this.percentileKeepers.Clear();

    /// <summary>Makes an accumulator.</summary>
    /// <param name="accumulatorName">A name <see cref="IsKnown"/> accepts.</param>
    /// <param name="groupingKey">The group's key, for sharing percentile keepers.</param>
    /// <param name="valueFieldName">The value field's name, for sharing percentile keepers.</param>
    /// <param name="interpolate">Whether percentiles interpolate (<c>-i</c>).</param>
    /// <param name="cancellation">Stops the sort a percentile needs.</param>
    /// <returns>The accumulator.</returns>
    public IStats1Accumulator Make(string accumulatorName, string groupingKey, string valueFieldName, bool interpolate, CancellationToken cancellation = default)
    {
        if (!TryGetPercentile(accumulatorName, out double percentile))
        {
            return FixedAccumulators[accumulatorName]();
        }

        bool isPrimary = !this.percentileKeepers.TryGetValue((valueFieldName, groupingKey), out PercentileKeeper? keeper);
        if (isPrimary)
        {
            keeper = new PercentileKeeper(interpolate, cancellation);
            this.percentileKeepers.Add((valueFieldName, groupingKey), keeper);
        }

        return new PercentileAccumulator(keeper!, percentile, isPrimary);
    }

    private static bool TryGetPercentile(string accumulatorName, out double percentile)
    {
        percentile = 50.0;
        if (accumulatorName == "median")
        {
            return true;
        }

        return accumulatorName.StartsWith('p')
            && GoFloatParser.TryParse(accumulatorName[1..], out percentile)
            && !(percentile < 0.0 || percentile > 100.0);
    }
}
