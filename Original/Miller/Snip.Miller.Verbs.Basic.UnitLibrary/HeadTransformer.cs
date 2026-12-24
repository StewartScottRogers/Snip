using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Basic;

/// <summary><c>head</c>'s record transformer: a negative count passes all but the last records of each group.</summary>
internal sealed class HeadTransformer : IInputLimitingTransformer
{
    private readonly long count;
    private readonly bool allButLast;
    private readonly bool ungrouped;
    private readonly IReadOnlyList<string> groupBy;
    private readonly Dictionary<string, long> countsByGroup = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Queue<HeldRecord>> windowsByGroup = new(StringComparer.Ordinal);

    /// <summary>Initializes a new instance of the <see cref="HeadTransformer"/> class.</summary>
    public HeadTransformer(long count, IReadOnlyList<string>? groupBy)
    {
        this.allButLast = count < 0;
        this.count = this.allButLast ? Math.Max(unchecked(-count), 0) : count;
        this.ungrouped = groupBy is null;
        this.groupBy = groupBy ?? [];
    }

    /// <inheritdoc/>
    /// <remarks>As Miller's, true once a record beyond the count has come, and never for a grouped or a negative count.</remarks>
    public bool IgnoresFurtherRecords { get; private set; }

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        if (!RecordValues.TryJoinSelected(record, this.groupBy, out string key))
        {
            return;
        }

        if (this.allButLast)
        {
            this.Window(new HeldRecord(record, context), key, sink);
            return;
        }

        long seen = this.countsByGroup.GetValueOrDefault(key) + 1;
        this.countsByGroup[key] = seen;
        if (seen <= this.count)
        {
            sink.Emit(record);
        }
        else
        {
            this.IgnoresFurtherRecords = this.ungrouped;
        }
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }

    private void Window(HeldRecord held, string key, IRecordSink sink)
    {
        if (!this.windowsByGroup.TryGetValue(key, out Queue<HeldRecord>? window))
        {
            window = new Queue<HeldRecord>();
            this.windowsByGroup[key] = window;
        }

        window.Enqueue(held);
        while (window.Count > this.count)
        {
            HeldRecord oldest = window.Dequeue();
            sink.Emit(oldest.Record, oldest.Context);
        }
    }
}
