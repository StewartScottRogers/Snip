using Snip.Miller.Verbs.Stats.Stats1;

namespace Snip.Miller.Verbs.Summaries;

/// <summary>Makes the statistics of <c>stats1</c> that this library's verbs show.</summary>
internal static class StatisticMaker
{
    /// <summary>Makes a statistic that has taken no values; a percentile does not interpolate, as mlr's <c>summary</c> does not.</summary>
    /// <param name="name">A name <c>stats1 -a</c> knows.</param>
    /// <param name="cancellation">Stops the sort a percentile needs.</param>
    /// <returns>The statistic.</returns>
    public static Stats1Statistic Make(string name, CancellationToken cancellation = default)
    {
        _ = Stats1Statistic.TryMake(name, interpolate: false, out Stats1Statistic? statistic, cancellation);
        return statistic!;
    }
}
