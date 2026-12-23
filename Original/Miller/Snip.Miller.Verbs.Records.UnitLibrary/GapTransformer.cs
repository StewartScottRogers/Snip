namespace Snip.Miller.Verbs.Records;

/// <summary>Passes every record, with an empty record before each one that starts a new batch.</summary>
/// <param name="startsBatch">Tells whether a record starts a new batch, given how many came before it. It is asked about every record in turn; what it says of the first has no effect.</param>
internal sealed class GapTransformer(Func<MillerMap, long, bool> startsBatch) : IRecordTransformer
{
    private long recordCount;

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        ArgumentNullException.ThrowIfNull(sink);
        if (startsBatch(record, this.recordCount) && this.recordCount > 0)
        {
            sink.Emit(new MillerMap());
        }

        sink.Emit(record);
        this.recordCount++;
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }
}
