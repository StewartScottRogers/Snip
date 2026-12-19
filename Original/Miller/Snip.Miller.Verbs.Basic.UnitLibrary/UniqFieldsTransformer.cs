using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Basic;

/// <summary>
/// <c>uniq -g</c> and <c>-x</c>'s record transformer: the distinct values of the grouping fields,
/// as each first appears, with their counts at end of stream (<c>-c</c>), or only the number of
/// distinct values (<c>-n</c>, always in a field named <c>count</c>).
/// </summary>
/// <param name="settings">The flags.</param>
internal sealed class UniqFieldsTransformer(UniqSettings settings) : IRecordTransformer
{
    private readonly HashSet<string> fieldNameSet = new(settings.FieldNames!, StringComparer.Ordinal);
    private readonly Dictionary<string, UniqGroup> groupsByKey = new(StringComparer.Ordinal);
    private readonly List<UniqGroup> groups = [];

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        IReadOnlyList<string> names = settings.InvertFieldNames ? [.. record.Names.Where(name => !this.fieldNameSet.Contains(name))] : settings.FieldNames!;
        if (!RecordValues.TrySelect(record, names, out string key, out List<MillerValue> values))
        {
            return;
        }

        if (this.groupsByKey.TryGetValue(key, out UniqGroup? group))
        {
            group.Count++;
            return;
        }

        group = new UniqGroup(names, values);
        this.groupsByKey[key] = group;
        this.groups.Add(group);
        if (!settings.ShowCounts && !settings.ShowDistinctCountOnly)
        {
            sink.Emit(group.ToRecord());
        }
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
        if (settings.ShowDistinctCountOnly)
        {
            MillerMap total = new();
            total.Put("count", MillerValue.FromInt(this.groups.Count));
            sink.Emit(total);
        }
        else if (settings.ShowCounts)
        {
            foreach (UniqGroup group in this.groups)
            {
                MillerMap record = group.ToRecord();
                record.Put(settings.OutputFieldName, MillerValue.FromInt(group.Count));
                sink.Emit(record);
            }
        }
    }

    /// <summary>One distinct set of grouping values.</summary>
    /// <param name="Names">The grouping fields' names when the group first appeared.</param>
    /// <param name="Values">The grouping fields' values.</param>
    private sealed record UniqGroup(IReadOnlyList<string> Names, List<MillerValue> Values)
    {
        public long Count { get; set; } = 1;

        public MillerMap ToRecord()
        {
            MillerMap record = new();
            for (int i = 0; i < this.Names.Count; i++)
            {
                record.Put(this.Names[i], this.Values[i].DeepCopy());
            }

            return record;
        }
    }
}
