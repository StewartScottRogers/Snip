using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Basic;

/// <summary><c>uniq -a</c>'s record transformer: each distinct record once, with its count (<c>-c</c>), or only the number of distinct records (<c>-n</c>).</summary>
/// <param name="settings">The flags.</param>
internal sealed class UniqRecordsTransformer(UniqSettings settings) : IRecordTransformer
{
    private readonly Dictionary<string, (HeldRecord Held, long Count)> distinct = new(StringComparer.Ordinal);
    private readonly List<string> order = [];

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        string key = RecordValues.RecordKey(record);
        if (this.distinct.TryGetValue(key, out (HeldRecord Held, long Count) seen))
        {
            this.distinct[key] = (seen.Held, seen.Count + 1);
            return;
        }

        // Only -c hands the record on at the end; without it the record would be kept for nothing.
        this.distinct[key] = (settings.ShowCounts ? new HeldRecord(record, context) : default, 1);
        this.order.Add(key);
        if (!settings.ShowCounts && !settings.ShowDistinctCountOnly)
        {
            sink.Emit(record);
        }
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
        if (settings.ShowCounts)
        {
            foreach ((HeldRecord held, long count) in this.order.Select(key => this.distinct[key]))
            {
                held.Record.PutAtStart(settings.OutputFieldName, MillerValue.FromInt(count));
                sink.Emit(held.Record, held.Context);
            }
        }
        else if (settings.ShowDistinctCountOnly)
        {
            MillerMap total = new();
            total.Put(settings.OutputFieldName, MillerValue.FromInt(this.order.Count));
            sink.Emit(total);
        }
    }
}
