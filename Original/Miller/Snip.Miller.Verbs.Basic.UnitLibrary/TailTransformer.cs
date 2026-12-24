using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Basic;

/// <summary><c>tail</c>'s record transformer: the last records of each group at end of stream, or each group's records from the nth on.</summary>
internal sealed class TailTransformer : IRecordTransformer
{
    private readonly long count;
    private readonly bool fromStart;
    private readonly IReadOnlyList<string> groupBy;
    private readonly Dictionary<string, long> countsByGroup = new(StringComparer.Ordinal);
    private readonly List<Queue<HeldRecord>> windows = [];
    private readonly Dictionary<string, Queue<HeldRecord>> windowsByGroup = new(StringComparer.Ordinal);

    /// <summary>Initializes a new instance of the <see cref="TailTransformer"/> class.</summary>
    public TailTransformer(long count, bool fromStart, IReadOnlyList<string> groupBy)
    {
        this.fromStart = fromStart;
        this.count = fromStart ? Math.Max(count - 1, 0) : Math.Max(count < 0 ? unchecked(-count) : count, 0);
        this.groupBy = groupBy;
    }

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        if (!RecordValues.TryJoinSelected(record, this.groupBy, out string key))
        {
            return;
        }

        if (this.fromStart)
        {
            long seen = this.countsByGroup.GetValueOrDefault(key) + 1;
            this.countsByGroup[key] = seen;
            if (seen > this.count)
            {
                sink.Emit(record);
            }

            return;
        }

        this.Keep(new HeldRecord(record, context), key);
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
        foreach (HeldRecord held in this.windows.SelectMany(window => window))
        {
            sink.Emit(held.Record, held.Context);
        }
    }

    private void Keep(HeldRecord held, string key)
    {
        if (!this.windowsByGroup.TryGetValue(key, out Queue<HeldRecord>? window))
        {
            window = new Queue<HeldRecord>();
            this.windowsByGroup[key] = window;
            this.windows.Add(window);
        }

        window.Enqueue(held);
        while (window.Count > this.count)
        {
            window.Dequeue();
        }
    }
}
