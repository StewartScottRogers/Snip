using Snip.Miller.Records;
using Snip.Miller.Verbs.Stats.Values;

namespace Snip.Miller.Verbs.Stats.Top;

/// <summary>
/// mlr 6.24.0's <c>top</c>: per group, the <c>n</c> largest or smallest values of each value field.
/// Records lacking a value or group-by field are skipped, and empty values are not counted. At end
/// of stream it prints, per group and rank, the group-by fields, the rank and each field's value
/// (empty past the values seen), or with <c>-a</c> the kept records themselves.
/// </summary>
/// <param name="settings">What the flags asked for.</param>
internal sealed class TopTransformer(TopSettings settings) : IRecordTransformer
{
    private readonly Dictionary<string, Group> groups = new(StringComparer.Ordinal);
    private readonly List<Group> groupOrder = [];

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        if (!RecordSelection.TrySelect(record, settings.ValueFieldNames, out _, out MillerValue[] values)
            || !RecordSelection.TrySelect(record, settings.GroupByFieldNames, out string groupingKey, out MillerValue[] groupByValues))
        {
            return;
        }

        if (!this.groups.TryGetValue(groupingKey, out Group? group))
        {
            group = new Group(groupByValues, [.. settings.ValueFieldNames.Select(_ => this.NewKeeper())]);
            this.groups.Add(groupingKey, group);
            this.groupOrder.Add(group);
        }

        this.Ingest(group, values, record, context);
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
        foreach (Group group in this.groupOrder)
        {
            if (settings.ShowFullRecords)
            {
                EmitRecords(group.Keepers[0], sink);
            }
            else
            {
                this.EmitValues(group, sink);
            }
        }
    }

    private void Ingest(Group group, MillerValue[] values, MillerMap record, RecordContext context)
    {
        for (int index = 0; index < values.Length; index++)
        {
            if (values[index].Kind != MillerValueKind.Empty)
            {
                group.Keepers[index].Add(values[index], settings.ShowFullRecords ? new TopRecord(record.Copy(), context) : null);
            }
        }
    }

    private static void EmitRecords(TopKeeper keeper, IRecordSink sink)
    {
        for (int rank = 0; rank < keeper.Size; rank++)
        {
            TopRecord kept = keeper.RecordAt(rank)!;
            sink.Emit(kept.Record.Copy(), kept.Context);
        }
    }

    private void EmitValues(Group group, IRecordSink sink)
    {
        for (long rank = 0; rank < settings.TopCount; rank++)
        {
            MillerMap output = new();
            for (int index = 0; index < group.GroupByValues.Length; index++)
            {
                output.Put(settings.GroupByFieldNames[index], group.GroupByValues[index]);
            }

            for (int index = 0; index < group.Keepers.Length; index++)
            {
                TopKeeper keeper = group.Keepers[index];
                output.Put(settings.OutputFieldName, MillerValue.FromInt(rank + 1));
                output.Put(settings.ValueFieldNames[index] + "_top", rank < keeper.Size ? keeper.ValueAt((int)rank) : MillerValue.Empty);
            }

            sink.Emit(output);
        }
    }

    private TopKeeper NewKeeper()
    {
        if (settings.TopCount < 0 || settings.TopCount > int.MaxValue)
        {
            throw new VerbRuntimeException("panic: runtime error: makeslice: len out of range\n", 2);
        }

        return new TopKeeper((int)settings.TopCount, settings.KeepLargest);
    }

    private sealed record Group(MillerValue[] GroupByValues, TopKeeper[] Keepers);
}
