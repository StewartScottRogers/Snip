using Snip.Miller.Verbs.Stats.Stats1;

namespace Snip.Miller.Verbs.Summaries;

/// <summary>What <c>summary</c> gathers about one field: only what the chosen summarizers need, so its values are kept only for the quartiles.</summary>
internal sealed class FieldSummary
{
    private const string FieldType = "field_type";

    // The summarizers that stats1 has too, under the same names, and that need no value kept.
    private static readonly HashSet<string> Statistics = new(StringComparer.Ordinal)
    {
        "count", "null_count", "distinct_count", "mode", "sum", "mean", "stddev", "var", "skewness", "minlen", "maxlen", "min", "max",
    };

    private readonly QuartileSpread spread;
    private readonly OrderedDictionary<string, bool> typeNames = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Stats1Statistic> statistics;
    private readonly bool keepsValues;
    private readonly List<MillerValue> values = [];
    private readonly Dictionary<string, MillerValue> quartiles = new(StringComparer.Ordinal);

    /// <summary>Initializes a new instance of the <see cref="FieldSummary"/> class, with no values taken.</summary>
    /// <param name="summarizers">The chosen summarizers.</param>
    /// <param name="spread">Computes the summarizers that quartiles give.</param>
    public FieldSummary(IReadOnlyList<string> summarizers, QuartileSpread spread)
    {
        this.spread = spread;
        this.statistics = summarizers.Where(Statistics.Contains).ToDictionary(name => name, name => StatisticMaker.Make(name), StringComparer.Ordinal);
        this.keepsValues = summarizers.Any(name => name != FieldType && !Statistics.Contains(name));
    }

    /// <summary>Gets every summarizer mlr 6.24.0 has, in the order it shows them.</summary>
    public static IReadOnlyList<string> AllSummarizers { get; } =
    [
        FieldType, "count", "null_count", "distinct_count", "mode", "sum", "mean", "stddev", "var", "skewness", "minlen", "maxlen",
        "min", "p25", "median", "p75", "max", "iqr", "lof", "lif", "uif", "uof",
    ];

    /// <summary>Takes one value of the field.</summary>
    /// <param name="value">The value; an empty one counts too.</param>
    public void Ingest(MillerValue value)
    {
        this.typeNames.TryAdd(value.TypeName, true);
        foreach (Stats1Statistic statistic in this.statistics.Values)
        {
            statistic.Ingest(value);
        }

        if (this.keepsValues)
        {
            this.values.Add(value);
        }
    }

    /// <summary>Gives one summarizer over the values taken; none may be taken afterwards.</summary>
    /// <param name="summarizer">A chosen summarizer.</param>
    /// <param name="cancellation">Stops the sort a quartile needs.</param>
    /// <returns>The summarizer's value; empty where the field's values do not give one.</returns>
    public MillerValue Emit(string summarizer, CancellationToken cancellation)
    {
        if (summarizer == FieldType)
        {
            return MillerValue.FromString(string.Join('-', this.typeNames.Keys));
        }

        return this.statistics.TryGetValue(summarizer, out Stats1Statistic? statistic)
            ? statistic.Emit()
            : this.spread.Compute(summarizer, name => this.Quartile(name, cancellation));
    }

    /// <summary>Gives a quartile. Each stats1 percentile keeps a list of its own, so one is made only now, for as long as it takes to read it.</summary>
    private MillerValue Quartile(string name, CancellationToken cancellation)
    {
        if (!this.quartiles.TryGetValue(name, out MillerValue? quartile))
        {
            Stats1Statistic statistic = StatisticMaker.Make(name, cancellation);
            this.values.ForEach(statistic.Ingest);
            quartile = statistic.Emit();
            this.quartiles.Add(name, quartile);
        }

        return quartile;
    }
}
