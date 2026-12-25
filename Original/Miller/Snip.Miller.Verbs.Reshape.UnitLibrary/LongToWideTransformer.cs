using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

/// <summary>
/// <c>reshape -s</c>: holds the records to the end of the stream, grouping them by their other
/// fields' names and then values, and emits one record per group with each key field value as a
/// field holding its value field value. A record lacking the key or value field is emitted at once.
/// </summary>
/// <param name="keyFieldName">The key field's name.</param>
/// <param name="valueFieldName">The value field's name.</param>
/// <param name="sortWideKeys">Whether the new fields are sorted (<c>-S</c>) rather than in first-seen order.</param>
/// <param name="naturalSort">Whether they are sorted naturally (<c>-n</c>) rather than lexically.</param>
internal sealed class LongToWideTransformer(string keyFieldName, string valueFieldName, bool sortWideKeys, bool naturalSort) : IRecordTransformer
{
    private readonly OrderedGroups<Bucket> groups = new();

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        MillerValue key = record.Get(keyFieldName);
        MillerValue value = record.Get(valueFieldName);
        if (key.Kind == MillerValueKind.Absent || value.Kind == MillerValueKind.Absent)
        {
            sink.Emit(record);
            return;
        }

        record.Remove(keyFieldName);
        record.Remove(valueFieldName);
        Bucket bucket = this.groups.GetOrAdd(RecordText.NamesJoined(record, null), RecordText.ValuesJoined(record, null), () => new Bucket(record));
        bucket.Pairs.Put(RecordText.Of(key), value.DeepCopy());
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
        foreach (Bucket bucket in this.groups.All())
        {
            foreach (string name in this.WideKeyOrder(bucket.Pairs))
            {
                bucket.Representative.Put(name, bucket.Pairs.Get(name));
            }

            sink.Emit(bucket.Representative);
        }
    }

    private IReadOnlyList<string> WideKeyOrder(MillerMap pairs)
    {
        if (!sortWideKeys)
        {
            return pairs.Names;
        }

        string[] names = [.. pairs.Names];
        if (naturalSort)
        {
            GoStableSort.Sort(names, NaturalOrder.Precedes);
        }
        else
        {
            Array.Sort(names, MillerTextEncoding.CompareBytes);
        }

        return names;
    }

    private sealed class Bucket(MillerMap representative)
    {
        public MillerMap Representative { get; } = representative;

        public MillerMap Pairs { get; } = new();
    }
}
