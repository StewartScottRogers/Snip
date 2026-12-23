namespace Snip.Miller.Verbs.Tallies;

/// <summary>
/// Counts the records of each group and, at the end, emits one record for each of the most or least frequent groups.
/// Groups with equal counts come in the order Go's <c>sort.Slice</c> leaves them, which the DSL's <c>sort</c> gives (ADR-0262).
/// </summary>
/// <param name="fieldNames">The group-by field names.</param>
/// <param name="maximumGroups">The most groups to emit; a negative number gives none.</param>
/// <param name="countFieldName">The field that takes the count, or <see langword="null"/> to leave the counts out.</param>
/// <param name="sortByCount">Sorts a map from grouping keys to counts, first group first.</param>
/// <param name="reader">Reads the grouping keys.</param>
internal sealed class FrequencyTransformer(
    IReadOnlyList<string> fieldNames,
    long maximumGroups,
    string? countFieldName,
    Func<MillerMap, MillerMap> sortByCount,
    TallyValueReader reader) : IRecordTransformer
{
    private readonly OrderedDictionary<string, (long Count, MillerMap Fields)> groups = new(StringComparer.Ordinal);

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        string? key = reader.GroupingKeyOf(record, fieldNames);
        if (key is not null)
        {
            this.groups[key] = this.groups.TryGetValue(key, out (long Count, MillerMap Fields) group)
                ? (group.Count + 1, group.Fields)
                : (1, this.FieldsOf(record));
        }
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
        MillerMap counts = new();
        foreach ((string key, (long count, _)) in this.groups)
        {
            counts.Put(key, MillerValue.FromInt(count));
        }

        int emitted = (int)Math.Clamp(maximumGroups, 0, counts.Count);
        foreach ((string key, MillerValue count) in sortByCount(counts).Take(emitted))
        {
            MillerMap fields = this.groups[key].Fields;
            if (countFieldName is not null)
            {
                fields.Put(countFieldName, count);
            }

            sink.Emit(fields);
        }
    }

    private MillerMap FieldsOf(MillerMap record)
    {
        MillerMap fields = new();
        foreach (string name in fieldNames)
        {
            fields.Put(name, record.Get(name));
        }

        return fields;
    }
}
