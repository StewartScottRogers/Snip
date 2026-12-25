namespace Snip.Miller.Verbs.BootstrapCi;

/// <summary>
/// Holds the value fields' values by group and, at the end of the stream, emits one record a group with each statistic
/// and its confidence interval.
/// </summary>
/// <param name="settings">What the flags say.</param>
/// <param name="draws">The run's random numbers.</param>
internal sealed class BootstrapCiTransformer(BootstrapCiSettings settings, IVerbRandomDraws draws) : IRecordTransformer
{
    private readonly Dictionary<string, ValueGroup> groupsByKey = new(StringComparer.Ordinal);
    private readonly List<ValueGroup> groups = [];
    private readonly ConfidenceIntervalEstimator estimator = new(settings, draws);

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        ArgumentNullException.ThrowIfNull(record);
        if (!settings.GroupByFieldNames.All(record.Contains))
        {
            return;
        }

        ValueGroup group = this.GroupOf(record);
        foreach (string name in settings.ValueFieldNames)
        {
            // A missing field gives absent, which is left out as an empty value is.
            MillerValue value = record.Get(name);
            if (value.Kind is not (MillerValueKind.Absent or MillerValueKind.Empty))
            {
                group.Add(name, value);
            }
        }
    }

    /// <summary>Computes every group's record before the first is emitted, as mlr does: the verbs after this one draw from the same random numbers.</summary>
    /// <param name="context">Where the stream ended.</param>
    /// <param name="sink">Receives the records.</param>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
        ArgumentNullException.ThrowIfNull(sink);
        List<MillerMap> outputs = [.. this.groups.Select(group => this.OutputOf(group, sink.Cancellation))];
        foreach (MillerMap output in outputs)
        {
            sink.Emit(output);
        }
    }

    private ValueGroup GroupOf(MillerMap record)
    {
        string key = string.Join(',', settings.GroupByFieldNames.Select(name => MillerValueString.KeyOf(record.Get(name))));
        if (this.groupsByKey.TryGetValue(key, out ValueGroup? group))
        {
            return group;
        }

        MillerMap groupByValues = new();
        foreach (string name in settings.GroupByFieldNames)
        {
            groupByValues.Put(name, record.Get(name).DeepCopy());
        }

        group = new ValueGroup(groupByValues);
        this.groupsByKey.Add(key, group);
        this.groups.Add(group);
        return group;
    }

    /// <summary>Works through the fields in the order first seen and, for each, the statistics in the order named: mlr's order, which decides what each draws.</summary>
    private MillerMap OutputOf(ValueGroup group, CancellationToken cancellation)
    {
        MillerMap output = group.GroupByValues;
        foreach ((string fieldName, List<MillerValue> values) in group.Fields)
        {
            foreach (string statisticName in settings.StatisticNames)
            {
                (MillerValue estimate, MillerValue low, MillerValue high) = this.estimator.Estimate(statisticName, values, cancellation);
                string outputName = $"{fieldName}_{statisticName}";

                // One map or array can be the estimate and an end, and a later verb may change either.
                output.Put(outputName, estimate.DeepCopy());
                output.Put(outputName + "_lo", low.DeepCopy());
                output.Put(outputName + "_hi", high.DeepCopy());
            }
        }

        return output;
    }
}
