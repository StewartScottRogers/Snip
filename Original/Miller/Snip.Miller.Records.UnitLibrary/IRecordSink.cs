namespace Snip.Miller.Records;

/// <summary>Where a record transformer sends the records it emits: the next verb in the chain, or the writer.</summary>
public interface IRecordSink
{
    /// <summary>
    /// Gets the run's cancellation. Emitting looks at it already, so only a transformer that may work for long without emitting, such as a
    /// sort at the end of the stream, looks at it itself (ADR-0381). A sink outside a run gives one that never comes.
    /// </summary>
    CancellationToken Cancellation => CancellationToken.None;

    /// <summary>
    /// Gets a value indicating whether the run wants no more records from a verb that makes its own stream (<c>seqgen</c>), which looks after
    /// each one it emits and then ends its stream (ADR-0511). A sink that cannot tell wants them all.
    /// </summary>
    bool WantsNoMoreRecords => false;

    /// <summary>Receives one emitted record, whose context is that of the record or end of stream the transformer is being given.</summary>
    /// <param name="record">The record; the sink owns it from now on.</param>
    void Emit(MillerMap record);

    /// <summary>
    /// Receives one emitted record with a context of its own, for a verb that hands a record on later (<c>tac</c>) or
    /// makes its own stream (<c>seqgen</c>): the next verb sees that <c>NR</c> and <c>FILENAME</c> (ADR-0240). A sink that
    /// has no use for the context ignores it.
    /// </summary>
    /// <param name="record">The record; the sink owns it from now on.</param>
    /// <param name="context">Where the record sits in its stream.</param>
    void Emit(MillerMap record, RecordContext context) => this.Emit(record);

    /// <summary>
    /// Says that the end of the stream carries <paramref name="context"/> from here on, for a verb that made its own
    /// stream; called at end of stream, after the last record. A sink that has no use for the context ignores it.
    /// </summary>
    /// <param name="context">The context after the last record.</param>
    void EndStreamAs(RecordContext context)
    {
    }
}
