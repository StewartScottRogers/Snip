using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

/// <summary>
/// <c>nest --implode --values --across-records</c>: holds the records with the field to the end of the
/// stream, grouping them by their other fields' names and then values, and emits each group's first
/// record with the group's values of the field joined. A record without the field is emitted at once.
/// </summary>
/// <param name="fieldName">The field.</param>
/// <param name="fieldSeparator">The nested field separator.</param>
internal sealed class NestImplodeValuesAcrossRecordsTransformer(string fieldName, string fieldSeparator) : IRecordTransformer
{
    private readonly OrderedGroups<Bucket> groups = new();

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        if (!record.Contains(fieldName))
        {
            sink.Emit(record);
            return;
        }

        Bucket bucket = this.groups.GetOrAdd(RecordText.NamesJoined(record, fieldName), RecordText.ValuesJoined(record, fieldName), () => new Bucket(record));
        bucket.Add(record.Get(fieldName), fieldSeparator.Length);
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
        foreach (Bucket bucket in this.groups.All())
        {
            bucket.Representative.Put(fieldName, MillerValue.FromString(string.Join(fieldSeparator, bucket.Values)));
            sink.Emit(bucket.Representative);
        }
    }

    private sealed class Bucket(MillerMap representative)
    {
        public MillerMap Representative { get; } = representative;

        public List<string> Values { get; } = [];

        private long joinedLength;

        /// <summary>Keeps a value's text, unless the joined texts would then be too long, so that no more are held than can be joined.</summary>
        public void Add(MillerValue value, int separatorLength)
        {
            MillerValueString.ThrowIfTooLong(value);
            this.joinedLength += (this.Values.Count == 0 ? 0 : separatorLength) + MillerValueString.LengthOf(value);
            MillerJoinedText.ThrowIfTooLong(this.joinedLength);
            this.Values.Add(RecordText.Of(value));
        }
    }
}
