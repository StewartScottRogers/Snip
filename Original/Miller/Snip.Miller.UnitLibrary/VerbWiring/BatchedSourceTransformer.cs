using Snip.Miller.Records;

namespace Snip.Miller.VerbWiring;

/// <summary>
/// A verb that makes the records itself (<c>seqgen</c>), wherever it is in the chain: the held output is written after each
/// 500 of them, as mlr 6.24.0 sends them on whatever <c>--records-per-batch</c> says, so an endless sequence streams.
/// Comments passed from the input do not come out of a chain that has one (<see cref="MillerChain.TakesComments"/>).
/// </summary>
/// <param name="source">The verb's transformer.</param>
/// <param name="output">Where the end of the chain holds its output.</param>
internal sealed class BatchedSourceTransformer(IRecordTransformer source, MillerOutput output) : IRecordTransformer
{
    private const int RecordsPerBatch = 500;

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink) => source.TransformRecord(record, context, sink);

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink) => source.EndOfStream(context, new BatchingSink(sink, output));

    private sealed class BatchingSink(IRecordSink next, MillerOutput output) : IRecordSink
    {
        private int recordsInBatch;

        public CancellationToken Cancellation => next.Cancellation;

        public void Emit(MillerMap record)
        {
            next.Emit(record);
            this.CountRecord();
        }

        public void Emit(MillerMap record, RecordContext context)
        {
            next.Emit(record, context);
            this.CountRecord();
        }

        public void EndStreamAs(RecordContext context) => next.EndStreamAs(context);

        private void CountRecord()
        {
            if (++this.recordsInBatch == RecordsPerBatch)
            {
                output.WriteHeld();
                this.recordsInBatch = 0;
            }
        }
    }
}
