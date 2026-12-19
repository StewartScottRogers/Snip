using Snip.Miller.Records;
using Snip.Miller.Verbs.Stats.Values;

namespace Snip.Miller.Verbs.Stats.CountDistinct;

/// <summary>
/// mlr 6.24.0's <c>count-distinct</c>: at end of stream, one record per distinct combination of the
/// chosen fields' values, with its count. Records lacking any of the fields are not counted.
/// </summary>
/// <param name="chooser">Chooses the fields to group by.</param>
/// <param name="outputFieldName">The count's field name (<c>-o</c>).</param>
internal sealed class CountDistinctTransformer(CountDistinctFieldChooser chooser, string outputFieldName) : IRecordTransformer
{
    private readonly Dictionary<string, Group> groups = new(StringComparer.Ordinal);
    private readonly List<Group> groupOrder = [];

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        IReadOnlyList<string> fieldNames = chooser.FieldNamesFor(record);
        if (!RecordSelection.TrySelect(record, fieldNames, out string groupingKey, out MillerValue[] values))
        {
            return;
        }

        if (!this.groups.TryGetValue(groupingKey, out Group? group))
        {
            group = new Group(fieldNames, values);
            this.groups.Add(groupingKey, group);
            this.groupOrder.Add(group);
        }

        group.Count++;
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
        foreach (Group group in this.groupOrder)
        {
            MillerMap output = new();
            for (int index = 0; index < group.FieldNames.Count; index++)
            {
                output.Put(group.FieldNames[index], group.Values[index]);
            }

            output.Put(outputFieldName, MillerValue.FromInt(group.Count));
            sink.Emit(output);
        }
    }

    private sealed class Group(IReadOnlyList<string> fieldNames, MillerValue[] values)
    {
        public IReadOnlyList<string> FieldNames { get; } = fieldNames;

        public MillerValue[] Values { get; } = values;

        public long Count { get; set; }
    }
}
