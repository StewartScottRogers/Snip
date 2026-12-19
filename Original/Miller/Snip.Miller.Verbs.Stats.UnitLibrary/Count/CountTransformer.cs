using Snip.Miller.Records;
using Snip.Miller.Verbs.Stats.Values;

namespace Snip.Miller.Verbs.Stats.Count;

/// <summary>
/// mlr 6.24.0's <c>count</c>: at end of stream, one record with the number of records, or with
/// <c>-g</c> one record per distinct combination of the group-by fields' values (records lacking
/// any of them are not counted), or with <c>-n</c> the number of such combinations.
/// </summary>
/// <param name="groupByFieldNames">The group-by field names, or <see langword="null"/> without <c>-g</c>.</param>
/// <param name="showDistinctCountOnly">Whether <c>-n</c> was given.</param>
/// <param name="outputFieldName">The count's field name.</param>
internal sealed class CountTransformer(IReadOnlyList<string>? groupByFieldNames, bool showDistinctCountOnly, string outputFieldName) : IRecordTransformer
{
    private readonly Dictionary<string, (MillerValue[] Values, long Count)> groups = new(StringComparer.Ordinal);
    private readonly List<string> groupOrder = [];
    private long ungroupedCount;

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        if (groupByFieldNames is null)
        {
            this.ungroupedCount++;
            return;
        }

        if (!RecordSelection.TrySelect(record, groupByFieldNames, out string groupingKey, out MillerValue[] values))
        {
            return;
        }

        if (this.groups.TryGetValue(groupingKey, out (MillerValue[] Values, long Count) group))
        {
            this.groups[groupingKey] = (group.Values, group.Count + 1);
            return;
        }

        this.groups[groupingKey] = (values, 1);
        this.groupOrder.Add(groupingKey);
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
        if (groupByFieldNames is null)
        {
            sink.Emit(SingleField(outputFieldName, this.ungroupedCount));
            return;
        }

        if (showDistinctCountOnly)
        {
            sink.Emit(SingleField(outputFieldName, this.groupOrder.Count));
            return;
        }

        foreach (string groupingKey in this.groupOrder)
        {
            (MillerValue[] values, long count) = this.groups[groupingKey];
            MillerMap output = new();
            for (int index = 0; index < values.Length; index++)
            {
                output.Put(groupByFieldNames[index], values[index]);
            }

            output.Put(outputFieldName, MillerValue.FromInt(count));
            sink.Emit(output);
        }
    }

    private static MillerMap SingleField(string name, long count)
    {
        MillerMap output = new();
        output.Put(name, MillerValue.FromInt(count));
        return output;
    }
}
