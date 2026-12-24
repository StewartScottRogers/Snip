using Snip.Miller.Records;
using Snip.Miller.Verbs.Stats.Values;

namespace Snip.Miller.Verbs.Stats.Stats2;

/// <summary>
/// mlr 6.24.0's <c>stats2</c>: bivariate statistics of field pairs, per group. By default one
/// record per group at end of stream; with <c>-s</c> every record passes through with its pair's
/// statistics so far; with <c>--fit</c> the records are held and come out at end of stream with
/// fitted values. Pairs with a missing or empty value are skipped; any other value that is not a
/// number stops mlr with <c>mlr: couldn't parse "..." as number.</c>
/// </summary>
/// <param name="settings">What the flags asked for.</param>
internal sealed class Stats2Transformer(Stats2Settings settings) : IRecordTransformer
{
    private readonly Dictionary<string, Stats2Group> groups = new(StringComparer.Ordinal);
    private readonly List<Stats2Group> groupOrder = [];

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        this.Ingest(record, context, sink.Cancellation);
        if (settings.Iterative)
        {
            sink.Emit(record);
        }
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
        if (settings.Iterative)
        {
            return;
        }

        foreach (Stats2Group group in this.groupOrder)
        {
            if (settings.HoldAndFit)
            {
                this.Fit(group, sink);
            }
            else
            {
                sink.Emit(this.Summarize(group));
            }
        }
    }

    private static double ToNumber(MillerValue value)
    {
        if (!value.IsNumeric)
        {
            throw new VerbRuntimeException($"mlr: couldn't parse \"{MillerValueString.Of(value)}\" as number.", 1);
        }

        return MillerArithmetic.ToDouble(value);
    }

    private static bool TryGetNonEmpty(MillerMap record, string fieldName, out MillerValue value)
    {
        value = record.Get(fieldName);
        return record.Contains(fieldName) && value.Kind != MillerValueKind.Empty;
    }

    private void Ingest(MillerMap record, RecordContext context, CancellationToken cancellation)
    {
        if (!RecordSelection.TrySelect(record, settings.GroupByFieldNames, out string groupingKey, out MillerValue[] groupByValues))
        {
            return;
        }

        if (!this.groups.TryGetValue(groupingKey, out Stats2Group? group))
        {
            group = new Stats2Group();
            this.groups.Add(groupingKey, group);
            this.groupOrder.Add(group);
        }

        group.GroupByValues = groupByValues;
        if (settings.HoldAndFit)
        {
            group.HeldRecords.Add((record, context));
        }

        for (int index = 0; index + 1 < settings.ValueFieldNames.Count; index += 2)
        {
            this.IngestPair(group, record, settings.ValueFieldNames[index], settings.ValueFieldNames[index + 1], cancellation);
        }
    }

    private void IngestPair(Stats2Group group, MillerMap record, string xName, string yName, CancellationToken cancellation)
    {
        List<IStats2Accumulator> accumulators = group.AccumulatorsFor(xName, yName);
        if (!TryGetNonEmpty(record, xName, out MillerValue x) || !TryGetNonEmpty(record, yName, out MillerValue y))
        {
            return;
        }

        foreach (string accumulatorName in settings.AccumulatorNames)
        {
            IStats2Accumulator accumulator = group.GetOrAdd(xName, yName, accumulatorName, () => Stats2AccumulatorFactory.Make(accumulatorName, xName, yName, settings.Verbose, cancellation));
            accumulator.Ingest(ToNumber(x), ToNumber(y));
        }

        if (settings.Iterative)
        {
            accumulators.ForEach(accumulator => accumulator.Populate(record));
        }
    }

    private MillerMap Summarize(Stats2Group group)
    {
        MillerMap output = new();
        for (int index = 0; index < settings.GroupByFieldNames.Count; index++)
        {
            output.Put(settings.GroupByFieldNames[index], group.GroupByValues[index]);
        }

        foreach (IStats2Accumulator accumulator in group.AllAccumulators())
        {
            accumulator.Populate(output);
        }

        return output;
    }

    private void Fit(Stats2Group group, IRecordSink sink)
    {
        foreach ((MillerMap record, RecordContext ownContext) in group.HeldRecords)
        {
            foreach ((string xName, string yName, List<IStats2Accumulator> accumulators) in group.Pairs())
            {
                foreach (IStats2Accumulator accumulator in accumulators.Where(_ => record.Contains(xName) && record.Contains(yName)))
                {
                    double x = ToNumber(record.Get(xName));
                    _ = ToNumber(record.Get(yName));
                    accumulator.Fit(x, record);
                }
            }

            sink.Emit(record, ownContext);
        }

        group.HeldRecords.Clear();
    }
}
