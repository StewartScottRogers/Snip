namespace Snip.Miller.Verbs.Sampling;

/// <summary>Holds every record and, at the end of the stream, emits each once in an order drawn by mlr's Knuth shuffle.</summary>
/// <param name="draws">The run's random numbers.</param>
internal sealed class ShuffleTransformer(IVerbRandomDraws draws) : IRecordTransformer
{
    private readonly List<HeldRecord> records = [];

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink) => this.records.Add(new HeldRecord(record, context));

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
        ArgumentNullException.ThrowIfNull(sink);
        this.Shuffle(sink.Cancellation);
        foreach (HeldRecord held in this.records)
        {
            sink.Emit(held.Record, held.Context);
        }
    }

    /// <summary>Swaps each place in turn with one drawn from it and those after it. mlr draws for the last place too, where there is only one choice.</summary>
    private void Shuffle(CancellationToken cancellation)
    {
        for (int place = 0; place < this.records.Count; place++)
        {
            cancellation.ThrowIfCancellationRequested();
            int chosen = place + (int)(draws.NextInt63() % (this.records.Count - place));
            (this.records[place], this.records[chosen]) = (this.records[chosen], this.records[place]);
        }
    }
}
