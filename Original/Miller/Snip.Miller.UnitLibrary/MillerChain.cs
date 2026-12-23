using Snip.Miller.Records;

namespace Snip.Miller;

/// <summary>
/// The <c>then</c> chain: each record goes through the verbs in order, every record a verb emits going on to the next
/// verb with the same context unless the verb gave it another, and the last verb's records to the writer. At end of
/// stream each verb in turn sees the end and emits what it held, before the next verb sees the end; a verb that made its
/// own stream may change the context the verbs after it end with.
/// </summary>
internal sealed class MillerChain
{
    private readonly IReadOnlyList<IRecordTransformer> transformers;
    private readonly List<IRecordSink> sinks = [];
    private RecordContext context = new() { RecordNumber = 0, FileRecordNumber = 0, FileName = "(stdin)", FileNumber = 0 };

    /// <summary>Initializes a new instance of the <see cref="MillerChain"/> class.</summary>
    /// <param name="transformers">The verbs' transformers, in chain order.</param>
    /// <param name="writer">Where the last verb's records go.</param>
    public MillerChain(IReadOnlyList<IRecordTransformer> transformers, IRecordSink writer)
    {
        this.transformers = transformers;
        for (int index = 0; index < transformers.Count; index++)
        {
            this.sinks.Add(new Link(this, index));
        }

        this.sinks.Add(writer);
    }

    /// <summary>Gets a value indicating whether a verb of the chain ignores every further record, so that an input without end may stop.</summary>
    public bool IgnoresFurtherRecords =>
        this.transformers.Any(transformer => transformer is IInputLimitingTransformer { IgnoresFurtherRecords: true });

    /// <summary>Sends one record from the input down the chain.</summary>
    /// <param name="record">The record.</param>
    /// <param name="recordContext">Where it sits in the input.</param>
    public void Send(MillerMap record, RecordContext recordContext)
    {
        this.context = recordContext;
        this.sinks[0].Emit(record);
    }

    /// <summary>Ends the stream through every verb in order.</summary>
    /// <param name="endContext">The context after the last record.</param>
    public void End(RecordContext endContext)
    {
        this.context = endContext;
        for (int index = 0; index < this.transformers.Count; index++)
        {
            this.transformers[index].EndOfStream(this.context, this.sinks[index + 1]);
        }
    }

    /// <summary>The way into one verb: a record emitted here is transformed by that verb.</summary>
    /// <param name="chain">The chain.</param>
    /// <param name="index">The verb's position.</param>
    private sealed class Link(MillerChain chain, int index) : IRecordSink
    {
        public void Emit(MillerMap record) => this.Emit(record, chain.context);

        public void Emit(MillerMap record, RecordContext context)
        {
            RecordContext outer = chain.context;
            chain.context = context;
            chain.transformers[index].TransformRecord(record, context, chain.sinks[index + 1]);
            chain.context = outer;
        }

        public void EndStreamAs(RecordContext context) => chain.context = context;
    }
}
