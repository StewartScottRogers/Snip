using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Stats.Stats2;

/// <summary>One stats2 group: its group-by values, its held records for <c>--fit</c>, and its accumulators by field pair in the order first seen.</summary>
internal sealed class Stats2Group
{
    private readonly List<(string XName, string YName, List<IStats2Accumulator> Accumulators)> pairs = [];
    private readonly Dictionary<(string XName, string YName, string AccumulatorName), IStats2Accumulator> byName = [];

    /// <summary>Gets or sets the group-by values of the group's latest record.</summary>
    public MillerValue[] GroupByValues { get; set; } = [];

    /// <summary>Gets the records held for <c>--fit</c>, each with the context it was read with.</summary>
    public List<(MillerMap Record, RecordContext Context)> HeldRecords { get; } = [];

    /// <summary>Gets a pair's accumulators, adding the pair on first use.</summary>
    /// <param name="xName">The first field's name.</param>
    /// <param name="yName">The second field's name.</param>
    /// <returns>The pair's accumulators, in the order made.</returns>
    public List<IStats2Accumulator> AccumulatorsFor(string xName, string yName)
    {
        foreach ((string x, string y, List<IStats2Accumulator> accumulators) in this.pairs)
        {
            if (x == xName && y == yName)
            {
                return accumulators;
            }
        }

        List<IStats2Accumulator> added = [];
        this.pairs.Add((xName, yName, added));
        return added;
    }

    /// <summary>Gets an accumulator of a pair, making it on first use.</summary>
    /// <param name="xName">The first field's name.</param>
    /// <param name="yName">The second field's name.</param>
    /// <param name="accumulatorName">The accumulator's name.</param>
    /// <param name="make">Makes the accumulator.</param>
    /// <returns>The accumulator.</returns>
    public IStats2Accumulator GetOrAdd(string xName, string yName, string accumulatorName, Func<IStats2Accumulator> make)
    {
        if (this.byName.TryGetValue((xName, yName, accumulatorName), out IStats2Accumulator? accumulator))
        {
            return accumulator;
        }

        accumulator = make();
        this.byName.Add((xName, yName, accumulatorName), accumulator);
        this.AccumulatorsFor(xName, yName).Add(accumulator);
        return accumulator;
    }

    /// <summary>Gets the pairs and their accumulators, in the order first seen.</summary>
    /// <returns>The pairs.</returns>
    public IEnumerable<(string XName, string YName, List<IStats2Accumulator> Accumulators)> Pairs() => this.pairs;

    /// <summary>Gets every accumulator, pair by pair.</summary>
    /// <returns>The accumulators.</returns>
    public IEnumerable<IStats2Accumulator> AllAccumulators() => this.pairs.SelectMany(pair => pair.Accumulators);
}
