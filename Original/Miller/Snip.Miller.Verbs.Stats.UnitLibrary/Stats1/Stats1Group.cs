using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Stats.Stats1;

/// <summary>
/// One stats1 group: its key, its group-by values, its sliding window, and its accumulators by
/// value field and accumulator name in the order first made.
/// </summary>
/// <param name="groupingKey">The group-by values' texts joined by commas.</param>
/// <param name="groupByValues">The group-by fields and their values.</param>
internal sealed class Stats1Group(string groupingKey, MillerMap groupByValues)
{
    private readonly Dictionary<(string ValueFieldName, string AccumulatorName), IStats1Accumulator> accumulators = [];
    private readonly List<(string OutputFieldName, IStats1Accumulator Accumulator)> ordered = [];

    /// <summary>Gets the group's key.</summary>
    public string GroupingKey { get; } = groupingKey;

    /// <summary>Gets the group-by fields and their values.</summary>
    public MillerMap GroupByValues { get; } = groupByValues;

    /// <summary>Gets the value fields of the group's last records, oldest first, for <c>-w</c>.</summary>
    public List<MillerMap> Window { get; } = [];

    /// <summary>Gets an accumulator, making it on first use.</summary>
    /// <param name="valueFieldName">The value field.</param>
    /// <param name="accumulatorName">The accumulator's name.</param>
    /// <param name="make">Makes the accumulator.</param>
    /// <returns>The accumulator.</returns>
    public IStats1Accumulator GetOrAdd(string valueFieldName, string accumulatorName, Func<IStats1Accumulator> make)
    {
        if (this.accumulators.TryGetValue((valueFieldName, accumulatorName), out IStats1Accumulator? accumulator))
        {
            return accumulator;
        }

        accumulator = make();
        this.accumulators.Add((valueFieldName, accumulatorName), accumulator);
        this.ordered.Add((valueFieldName + "_" + accumulatorName, accumulator));
        return accumulator;
    }

    /// <summary>Gets every accumulator.</summary>
    /// <returns>The accumulators.</returns>
    public IEnumerable<IStats1Accumulator> Accumulators() => this.ordered.Select(entry => entry.Accumulator);

    /// <summary>Gets every accumulator with its output field name, in the order made: a value field's accumulators are all made together, so they come grouped by value field in the order first seen.</summary>
    /// <returns>The output field names and accumulators.</returns>
    public IEnumerable<(string OutputFieldName, IStats1Accumulator Accumulator)> NamedAccumulators() => this.ordered;
}
