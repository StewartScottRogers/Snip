using System.Text;
using Snip.Miller.Records;
using Snip.Miller.Verbs.Stats.Values;

namespace Snip.Miller.Verbs.Stats.Stats1;

/// <summary>
/// mlr 6.24.0's <c>stats1</c>: univariate statistics of value fields, per group. By default one
/// record per group at end of stream; with <c>-s</c> each record also gets its group's statistics so
/// far; with <c>-w</c> each record gets the statistics of its group's last <c>n</c> records. Empty
/// values are skipped by every accumulator but <c>null_count</c>.
/// </summary>
/// <param name="settings">What the flags asked for.</param>
internal sealed class Stats1Transformer(Stats1Settings settings) : IRecordTransformer
{
    private readonly Stats1AccumulatorFactory factory = new();
    private readonly List<string> groupByFieldNamesForOutput = settings.GroupByFieldMatcher is null ? [.. settings.GroupByFieldNames] : [];
    private readonly Dictionary<string, Stats1Group> groups = new(StringComparer.Ordinal);
    private readonly List<Stats1Group> groupOrder = [];

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        if (!this.TryGetGroupingKey(record, out string groupingKey, out MillerMap? groupByValues))
        {
            return;
        }

        Stats1Group group = this.GetOrAddGroup(groupingKey, groupByValues ?? SelectGroupByValues(record, settings.GroupByFieldNames));
        if (settings.WindowSize > 0)
        {
            this.IngestWindow(group, record, sink.Cancellation);
        }
        else
        {
            this.Ingest(group, record, sink.Cancellation);
        }

        if (this.EmitsPerRecord)
        {
            this.EmitInto(record, groupByValues ?? group.GroupByValues, group);
            sink.Emit(record);
        }
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
        if (this.EmitsPerRecord)
        {
            return;
        }

        foreach (Stats1Group group in this.groupOrder)
        {
            MillerMap output = new();
            this.EmitInto(output, group.GroupByValues, group);
            sink.Emit(output);
        }
    }

    private bool EmitsPerRecord => settings.Iterative || settings.WindowSize > 0;

    private static MillerMap SelectGroupByValues(MillerMap record, IReadOnlyList<string> fieldNames)
    {
        MillerMap values = new();
        foreach (string fieldName in fieldNames)
        {
            values.Put(fieldName, record.Get(fieldName));
        }

        return values;
    }

    private Stats1Group GetOrAddGroup(string groupingKey, MillerMap groupByValues)
    {
        if (!this.groups.TryGetValue(groupingKey, out Stats1Group? group))
        {
            group = new Stats1Group(groupingKey, groupByValues);
            this.groups.Add(groupingKey, group);
            this.groupOrder.Add(group);
        }

        return group;
    }

    private bool TryGetGroupingKey(MillerMap record, out string groupingKey, out MillerMap? groupByValues)
    {
        if (settings.GroupByFieldMatcher is null)
        {
            groupByValues = null;
            return RecordSelection.TrySelect(record, settings.GroupByFieldNames, out groupingKey, out _);
        }

        StringBuilder key = new();
        groupByValues = new MillerMap();
        foreach (KeyValuePair<string, MillerValue> field in record.Where(field => settings.GroupByFieldMatcher.Matches(field.Key)))
        {
            if (!this.groupByFieldNamesForOutput.Contains(field.Key))
            {
                this.groupByFieldNamesForOutput.Add(field.Key);
            }

            key.Append(groupByValues.Count > 0 ? "," : string.Empty).Append(MillerValueString.KeyOf(field.Value));
            groupByValues.Put(field.Key, field.Value);
        }

        groupingKey = key.ToString();
        return true;
    }

    private void IngestWindow(Stats1Group group, MillerMap record, CancellationToken cancellation)
    {
        if (group.Window.Count >= settings.WindowSize)
        {
            group.Window.RemoveAt(0);
        }

        group.Window.Add(this.WindowEntry(record));
        foreach (IStats1Accumulator accumulator in group.Accumulators())
        {
            accumulator.Reset();
        }

        foreach (MillerMap entry in group.Window)
        {
            this.Ingest(group, entry, cancellation);
        }
    }

    private MillerMap WindowEntry(MillerMap record)
    {
        MillerMap entry = new();
        foreach (KeyValuePair<string, MillerValue> field in this.SelectedValueFields(record))
        {
            entry.Put(field.Key, field.Value);
        }

        return entry;
    }

    private IEnumerable<KeyValuePair<string, MillerValue>> SelectedValueFields(MillerMap record)
    {
        if (settings.ValueFieldMatcher is not null)
        {
            return record.Where(field => settings.ValueFieldMatcher.Matches(field.Key)).ToList();
        }

        return settings.ValueFieldNames
            .Where(record.Contains)
            .Select(name => new KeyValuePair<string, MillerValue>(name, record.Get(name)))
            .ToList();
    }

    private void Ingest(Stats1Group group, MillerMap record, CancellationToken cancellation)
    {
        foreach ((string valueFieldName, MillerValue value) in this.SelectedValueFields(record))
        {
            foreach (string accumulatorName in settings.AccumulatorNames)
            {
                IStats1Accumulator accumulator = group.GetOrAdd(
                    valueFieldName,
                    accumulatorName,
                    () => this.factory.Make(accumulatorName, group.GroupingKey, valueFieldName, settings.Interpolate, cancellation));
                if (value.Kind != MillerValueKind.Empty || accumulatorName == "null_count")
                {
                    accumulator.Ingest(value);
                }
            }
        }
    }

    private void EmitInto(MillerMap output, MillerMap groupByValues, Stats1Group group)
    {
        foreach (string groupByFieldName in this.groupByFieldNamesForOutput.Where(groupByValues.Contains))
        {
            output.Put(groupByFieldName, groupByValues.Get(groupByFieldName));
        }

        foreach ((string outputFieldName, IStats1Accumulator accumulator) in group.NamedAccumulators())
        {
            output.Put(outputFieldName, accumulator.Emit());
        }
    }
}
