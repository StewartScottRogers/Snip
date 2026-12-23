namespace Snip.Miller.Verbs.Records;

/// <summary>
/// Emits each record as many times as asked. The count can come from the data, so each copy is made only when the one
/// before it has gone to the sink; mlr makes them all first.
/// </summary>
/// <param name="countOf">Gives how many copies of a record to emit; none when it is not positive.</param>
internal sealed class RepeatTransformer(Func<MillerMap, long> countOf) : IRecordTransformer
{
    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(sink);
        long count = countOf(record);
        for (long made = 0; made < count; made++)
        {
            sink.Emit(record.Copy());
        }
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }
}
