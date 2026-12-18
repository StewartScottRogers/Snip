using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Stats.Stats1;

/// <summary>One univariate statistic over a stream of values, as mlr 6.24.0's stats1 and merge-fields keep it.</summary>
internal interface IStats1Accumulator
{
    /// <summary>Takes one value.</summary>
    /// <param name="value">The value; never empty except for <c>null_count</c>.</param>
    void Ingest(MillerValue value);

    /// <summary>Gives the statistic over the values taken so far.</summary>
    /// <returns>The statistic; empty where there is none yet.</returns>
    MillerValue Emit();

    /// <summary>Forgets every value taken, as merge-fields does between records.</summary>
    void Reset();
}
