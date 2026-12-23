namespace Snip.Miller.Verbs.Records;

/// <summary>Holds every record and, at the end of the stream, emits them last first, each with its own context.</summary>
internal sealed class TacTransformer : IRecordTransformer
{
    private readonly Stack<HeldRecord> held = new();

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink) => this.held.Push(new HeldRecord(record, context));

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
        ArgumentNullException.ThrowIfNull(sink);
        while (this.held.TryPop(out HeldRecord last))
        {
            sink.Emit(last.Record, last.Context);
        }
    }
}
