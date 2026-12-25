namespace Snip.Miller.Verbs.Sampling;

/// <summary>Holds every record and, at the end of the stream, emits copies of records drawn from them with replacement.</summary>
/// <param name="sampleCount">How many records to emit: -1 for as many as came in; any other negative number emits none.</param>
/// <param name="draws">The run's random numbers.</param>
internal sealed class BootstrapTransformer(long sampleCount, IVerbRandomDraws draws) : IRecordTransformer
{
    private readonly List<HeldRecord> records = [];

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink) => this.records.Add(new HeldRecord(record, context));

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
        ArgumentNullException.ThrowIfNull(sink);
        foreach (int index in this.DrawIndexes(sampleCount == -1 ? this.records.Count : sampleCount, sink.Cancellation))
        {
            HeldRecord held = this.records[index];
            sink.Emit(held.Record.Copy(), held.Context);
        }
    }

    /// <summary>Makes every draw before any record is emitted, as mlr does: the verbs after this one draw from the same numbers.</summary>
    private List<int> DrawIndexes(long count, CancellationToken cancellation)
    {
        if (count > 0 && this.records.Count == 0)
        {
            throw GoPanic.Of("index out of range [0] with length 0");
        }

        List<int> indexes = [];
        for (long drawn = 0; drawn < count; drawn++)
        {
            cancellation.ThrowIfCancellationRequested();
            indexes.Add((int)(draws.NextInt63() % this.records.Count));
        }

        return indexes;
    }
}
