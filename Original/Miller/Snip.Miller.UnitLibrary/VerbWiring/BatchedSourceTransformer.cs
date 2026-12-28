using Snip.Miller.Records;

namespace Snip.Miller.VerbWiring;

/// <summary>
/// A verb that makes the records itself (<c>seqgen</c>), wherever it is in the chain: the held output is written after each
/// 500 of them, as mlr 6.24.0 sends them on whatever <c>--records-per-batch</c> says, so an endless sequence streams.
/// Comments passed from the input do not come out of a chain that has one (<see cref="MillerChain.TakesComments"/>).
/// <para>
/// Between batches the source is told to stop when the chain has failed, or one batch and one more for each verb on the way
/// after a verb such as <c>head</c> has come to ignore every further record, which is what mlr 6.24.0 mostly counts to (ADR-0511).
/// </para>
/// </summary>
/// <param name="source">The verb's transformer.</param>
/// <param name="output">Where the end of the chain holds its output.</param>
internal sealed class BatchedSourceTransformer(IRecordTransformer source, MillerOutput output) : IRecordTransformer
{
    private const int RecordsPerBatch = 500;

    private MillerChain? chain;
    private int position;

    /// <summary>Gives the source the chain it is in, whose later verbs can end its stream.</summary>
    /// <param name="joined">The chain.</param>
    /// <param name="index">The source's position in it.</param>
    public void JoinChain(MillerChain joined, int index)
    {
        this.chain = joined;
        this.position = index;
    }

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink) => source.TransformRecord(record, context, sink);

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink) => source.EndOfStream(context, new BatchingSink(sink, output, this));

    private sealed class BatchingSink(IRecordSink next, MillerOutput output, BatchedSourceTransformer owner) : IRecordSink
    {
        private long records;
        private long stopAt = long.MaxValue;

        public bool WantsNoMoreRecords { get; private set; }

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
            if (++this.records % RecordsPerBatch == 0)
            {
                output.WriteHeld();
                this.WantsNoMoreRecords = this.IsStreamToEnd();
            }
        }

        /// <summary>Tells, after a whole batch, whether the source ends its stream here.</summary>
        private bool IsStreamToEnd()
        {
            if (owner.chain?.VerbsUpToOneIgnoringFurtherRecords(owner.position) is int verbsBetween)
            {
                this.stopAt = Math.Min(this.stopAt, this.records + (RecordsPerBatch * (1L + verbsBetween)));
            }

            return this.records >= this.stopAt || owner.chain?.HasFailed == true;
        }
    }
}
