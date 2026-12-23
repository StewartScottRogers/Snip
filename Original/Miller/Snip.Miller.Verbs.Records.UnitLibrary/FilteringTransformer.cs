namespace Snip.Miller.Verbs.Records;

/// <summary>Passes the records a test accepts and drops the others (<c>grep</c>, <c>skip-trivial-records</c>).</summary>
/// <param name="passes">Tells whether a record passes.</param>
internal sealed class FilteringTransformer(Func<MillerMap, bool> passes) : IRecordTransformer
{
    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        ArgumentNullException.ThrowIfNull(sink);
        if (passes(record))
        {
            sink.Emit(record);
        }
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }
}
