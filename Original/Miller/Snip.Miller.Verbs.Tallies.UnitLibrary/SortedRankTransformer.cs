namespace Snip.Miller.Verbs.Tallies;

/// <summary>
/// <c>rank --sorted</c>: gives each record its ranks as it passes, comparing the text of each value only with the one
/// before it in its group, so <c>1</c> and <c>1.0</c> differ and unsorted input gets wrong ranks.
/// </summary>
/// <param name="fieldNames">The fields to rank.</param>
/// <param name="groupByFieldNames">The group-by field names.</param>
/// <param name="reader">Reads grouping keys and values' texts.</param>
internal sealed class SortedRankTransformer(IReadOnlyList<string> fieldNames, IReadOnlyList<string> groupByFieldNames, TallyValueReader reader) : IRecordTransformer
{
    private readonly Dictionary<(string GroupingKey, string FieldName), RunningRank> ranks = [];

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        string? key = reader.GroupingKeyOf(record, groupByFieldNames);
        if (key is not null)
        {
            foreach (string fieldName in fieldNames.Where(record.Contains))
            {
                RunningRank rank = this.ranks.GetValueOrDefault((key, fieldName)).After(reader.TextOf(record.Get(fieldName)));
                this.ranks[(key, fieldName)] = rank;
                record.Put(fieldName + "_rank", MillerValue.FromInt(rank.Rank));
            }
        }

        sink.Emit(record);
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }

    private readonly record struct RunningRank(long Count, long Rank, string? Text)
    {
        public RunningRank After(string text) => new(this.Count + 1, text == this.Text ? this.Rank : this.Count + 1, text);
    }
}
