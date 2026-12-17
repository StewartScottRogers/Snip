namespace Snip.Miller.Records;

/// <summary>
/// The contract every Miller verb implements: it is called once per record in stream order, then
/// once at end of stream, and sends any records it emits to the sink.
/// </summary>
public interface IRecordTransformer
{
    /// <summary>Takes one record and emits none, one or many to <paramref name="sink"/>.</summary>
    /// <param name="record">The record; the transformer owns it and may change it or emit it.</param>
    /// <param name="context">Where the record sits in the input.</param>
    /// <param name="sink">Where emitted records go.</param>
    void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink);

    /// <summary>Takes the end of the stream and emits any records still held (as <c>sort</c> and <c>tac</c> do).</summary>
    /// <param name="context">The context after the last record.</param>
    /// <param name="sink">Where emitted records go.</param>
    void EndOfStream(RecordContext context, IRecordSink sink);
}
