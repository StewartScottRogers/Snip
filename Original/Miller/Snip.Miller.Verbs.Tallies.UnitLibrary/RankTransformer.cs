namespace Snip.Miller.Verbs.Tallies;

/// <summary>
/// Holds every record and, at the end, emits them in their order, each with the ranks of its values in their groups. A
/// record without the group-by fields passes unchanged. Like mlr, every record goes on with the context of the end of the stream.
/// </summary>
/// <param name="fieldNames">The fields to rank.</param>
/// <param name="groupByFieldNames">The group-by field names.</param>
/// <param name="order">The order of the values.</param>
/// <param name="reader">Reads the grouping keys.</param>
internal sealed class RankTransformer(IReadOnlyList<string> fieldNames, IReadOnlyList<string> groupByFieldNames, CollatingOrder order, TallyValueReader reader) : IRecordTransformer
{
    private readonly List<(MillerMap Record, Dictionary<string, ValueRanks>? Group)> held = [];
    private readonly Dictionary<string, Dictionary<string, ValueRanks>> groups = new(StringComparer.Ordinal);

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        string? key = reader.GroupingKeyOf(record, groupByFieldNames);
        if (key is null)
        {
            this.held.Add((record, null));
            return;
        }

        if (!this.groups.TryGetValue(key, out Dictionary<string, ValueRanks>? group))
        {
            group = new(StringComparer.Ordinal);
            this.groups.Add(key, group);
        }

        this.held.Add((record, group));
        foreach (string fieldName in fieldNames.Where(record.Contains))
        {
            if (!group.TryGetValue(fieldName, out ValueRanks? ranks))
            {
                ranks = new ValueRanks(order);
                group.Add(fieldName, ranks);
            }

            ranks.Add(record.Get(fieldName));
        }
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
        foreach ((MillerMap record, Dictionary<string, ValueRanks>? group) in this.held)
        {
            if (group is not null)
            {
                this.PutRanks(record, group);
            }

            sink.Emit(record);
        }
    }

    /// <summary>Adds the ranks; a field this verb itself added after the values were taken (<c>-f x,x_rank</c>) has none, and mlr panics.</summary>
    private void PutRanks(MillerMap record, Dictionary<string, ValueRanks> group)
    {
        foreach (string fieldName in fieldNames.Where(record.Contains))
        {
            ValueRanks ranks = group.TryGetValue(fieldName, out ValueRanks? found) ? found : throw VerbStoppedException.NilPointerPanic();
            record.Put(fieldName + "_rank", MillerValue.FromInt(ranks.RankOf(record.Get(fieldName))));
        }
    }
}
