namespace Snip.Miller.Verbs.Records;

/// <summary>
/// Drops every record of the input and, at its end, emits the counters. They are a stream of their own: the verbs after
/// this one see <c>NR</c> from 1 and <c>FILENAME</c> as <c>seqgen</c>, at the end of the stream too. The counting ends at the
/// stop, or once the sink wants no more records.
/// </summary>
/// <param name="fieldName">The counters' field name.</param>
/// <param name="start">The first counter, emitted with the text it was given in.</param>
/// <param name="isPastStop">Tells whether a counter is past the last one.</param>
/// <param name="next">Gives the counter after one.</param>
internal sealed class SeqgenTransformer(string fieldName, MillerValue start, Func<MillerValue, bool> isPastStop, Func<MillerValue, MillerValue> next) : IRecordTransformer
{
    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
        ArgumentNullException.ThrowIfNull(sink);
        RecordContext own = new() { RecordNumber = 0, FileRecordNumber = 0, FileName = "seqgen", FileNumber = 1 };
        for (MillerValue counter = start; !sink.WantsNoMoreRecords && !isPastStop(counter); counter = next(counter))
        {
            own = own with { RecordNumber = own.RecordNumber + 1, FileRecordNumber = own.FileRecordNumber + 1 };
            MillerMap record = new();
            record.Put(fieldName, counter);
            sink.Emit(record, own);
        }

        sink.EndStreamAs(own);
    }
}
