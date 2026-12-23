namespace Snip.Miller.Verbs.Tallies;

/// <summary>
/// Holds every record that has the group-by fields and, at the end, emits them group by group, each with the size of its
/// group and with the context it was read with. Records without the fields are dropped.
/// </summary>
/// <param name="groupByFieldNames">The group-by field names.</param>
/// <param name="countFieldName">The field that takes the group's size.</param>
/// <param name="reader">Reads the grouping keys.</param>
internal sealed class CountSimilarTransformer(IReadOnlyList<string> groupByFieldNames, string countFieldName, TallyValueReader reader) : IRecordTransformer
{
    private readonly OrderedDictionary<string, List<(MillerMap Record, RecordContext Context)>> groups = new(StringComparer.Ordinal);

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        string? key = reader.GroupingKeyOf(record, groupByFieldNames);
        if (key is null)
        {
            return;
        }

        if (!this.groups.TryGetValue(key, out List<(MillerMap Record, RecordContext Context)>? group))
        {
            group = [];
            this.groups.Add(key, group);
        }

        group.Add((record, context));
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
        foreach (List<(MillerMap Record, RecordContext Context)> group in this.groups.Values)
        {
            MillerValue size = MillerValue.FromInt(group.Count);
            foreach ((MillerMap record, RecordContext readContext) in group)
            {
                record.Put(countFieldName, size);
                sink.Emit(record, readContext);
            }
        }
    }
}
