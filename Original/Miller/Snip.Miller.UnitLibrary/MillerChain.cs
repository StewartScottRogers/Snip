using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using Snip.Miller.Dsl.Parser;
using Snip.Miller.Records;
using Snip.Miller.VerbWiring;

namespace Snip.Miller;

/// <summary>
/// The <c>then</c> chain: each record goes through the verbs in order, every record a verb emits going on to the next
/// verb with the same context unless the verb gave it another, and the last verb's records to the writer. At end of
/// stream each verb in turn sees the end and emits what it held, before the next verb sees the end; a verb that made its
/// own stream may change the context the verbs after it end with.
/// <para>
/// mlr 6.24.0 runs a whole batch through one verb before the next verb sees it, so a <c>tee</c> or <c>split</c> has been given the
/// batch, and has mostly written it, when a verb after it, or the writer, fails on one of its records (ADR-0255). Here such a
/// failure is held back until the verbs before it have had the rest of the batch (<see cref="HasFailed"/>) and the end of the
/// stream; then <see cref="End"/> throws it. A record the writer stops at (<see cref="MillerStopException.IsDataError"/>) is held back until the end of the batch in every chain (ADR-0374, ADR-0428).
/// </para>
/// <para>
/// A verb hands a record on from inside its own call, so the call stack grows with the chain. .NET cannot catch a stack overflow, so
/// a record goes on on a fresh stack when the current one is nearly full, and past the last of those the run stops with an
/// error (ADR-0277).
/// </para>
/// </summary>
internal sealed class MillerChain
{
    private readonly IReadOnlyList<IRecordTransformer> transformers;
    private readonly List<Link> links = [];
    private readonly int firstOutputVerb;
    private readonly CancellationToken cancellation;
    private readonly bool makesItsOwnRecords;
    private RecordContext context = new() { RecordNumber = 0, FileRecordNumber = 0, FileName = "(stdin)", FileNumber = 0 };
    private int running;
    private Failure? failure;

    /// <summary>Initializes a new instance of the <see cref="MillerChain"/> class.</summary>
    /// <param name="transformers">The verbs' transformers, in chain order.</param>
    /// <param name="writer">Where the last verb's records go.</param>
    /// <param name="cancellation">Stops the run: every record given to a verb or the writer looks at it.</param>
    public MillerChain(IReadOnlyList<IRecordTransformer> transformers, IRecordSink writer, CancellationToken cancellation = default)
    {
        this.cancellation = cancellation;
        this.transformers = transformers;
        this.firstOutputVerb = transformers.TakeWhile(transformer => transformer is not OutputVerbTransformer).Count();
        this.makesItsOwnRecords = transformers.Any(transformer => transformer is BatchedSourceTransformer);
        for (int index = 0; index < transformers.Count; index++)
        {
            IRecordTransformer transformer = transformers[index];
            (transformer as BatchedSourceTransformer)?.JoinChain(this, index);
            int next = index + 1;
            this.links.Add(new Link(this, index, (record, recordContext) => transformer.TransformRecord(record, recordContext, this.links[next])));
        }

        this.links.Add(new Link(this, transformers.Count, (record, recordContext) => writer.Emit(record, recordContext)));
    }

    /// <summary>Gets what is told where each record from the input sits, just before the first verb takes it (<c>--nr-progress-mod</c>).</summary>
    public Action<RecordContext> BeforeFirstVerb { get; init; } = _ => { };

    /// <summary>
    /// Gets a value indicating whether a verb of the chain ignores every further record, so that an input without end may
    /// stop. Never past <c>tee</c> or <c>split</c>, whose files get every record.
    /// </summary>
    public bool IgnoresFurtherRecords => this.VerbsIgnoringFurtherRecords > 0;

    /// <summary>Gets how many verbs ignore every further record, those past <c>tee</c> or <c>split</c> left out as for <see cref="IgnoresFurtherRecords"/>.</summary>
    public int VerbsIgnoringFurtherRecords => this.transformers
        .Take(this.firstOutputVerb)
        .Count(transformer => transformer is IInputLimitingTransformer { IgnoresFurtherRecords: true });

    /// <summary>
    /// Counts the verbs between the one at <paramref name="position"/> and the first after it that ignores every further record. mlr 6.24.0
    /// passes that news back one verb at a time, up to a <c>tee</c> (measured); a <c>split</c> ends it too, for its files.
    /// </summary>
    /// <param name="position">The position of the verb that asks.</param>
    /// <returns>The count, or <see langword="null"/> when no verb that the news comes back from ignores further records.</returns>
    public int? VerbsUpToOneIgnoringFurtherRecords(int position)
    {
        for (int index = position + 1; index < this.transformers.Count && this.transformers[index] is not OutputVerbTransformer; index++)
        {
            if (this.transformers[index] is IInputLimitingTransformer { IgnoresFurtherRecords: true })
            {
                return index - position - 1;
            }
        }

        return null;
    }

    /// <summary>
    /// Gets a value indicating whether a comment passed now comes out at the end of the chain: not once a verb or the writer has failed,
    /// and never through a verb that makes the records itself, which takes nothing from the verbs before it.
    /// </summary>
    public bool TakesComments => !this.HasFailed && !this.makesItsOwnRecords;

    /// <summary>Gets a value indicating whether a failure is held back, so that the input need be read no further than this batch.</summary>
    public bool HasFailed => this.failure is not null;

    /// <summary>
    /// Throws the failure of a writer that stopped at a record, if there is one, at the end of a batch that is not the last: mlr ends then, and the verbs do not see
    /// the end of the stream. After a <c>tee</c> or <c>split</c> it stays held back, for their files.
    /// </summary>
    public void ThrowDataError()
    {
        if (this.firstOutputVerb == this.transformers.Count)
        {
            this.failure?.RestoreTo(this).Throw();
        }
    }

    /// <summary>Tells whether an exception is one a verb or the writer ends the run with, rather than a defect or a closed standard output.</summary>
    /// <param name="exception">The exception.</param>
    /// <returns>Whether it is.</returns>
    public static bool EndsTheRun(Exception exception) =>
        exception is Dsl.Evaluator.MillerDslException or Verbs.Stats.VerbRuntimeException or MillerStopException or MillerAbsentTextException or Formats.Abstractions.MillerFormatException;

    /// <summary>Sends one record from the input down the chain.</summary>
    /// <param name="record">The record.</param>
    /// <param name="recordContext">Where it sits in the input.</param>
    public void Send(MillerMap record, RecordContext recordContext)
    {
        this.context = recordContext;
        this.BeforeFirstVerb(recordContext);
        this.links[0].Emit(record);
    }

    /// <summary>Ends the stream through every verb in order, up to one that has failed, whose failure is then thrown.</summary>
    /// <param name="endContext">The context after the last record.</param>
    public void End(RecordContext endContext)
    {
        this.context = endContext;
        this.EndFrom(0);
    }

    /// <summary>Ends the stream through the verbs after the one that has just thrown, which emit what they held. A writer that failed too throws again: its output has ended.</summary>
    public void EndAfterFailedVerb()
    {
        this.failure = this.links[^1].IsClosed ? this.failure : null;
        this.EndFrom(this.running + 1);
    }

    private void EndFrom(int first)
    {
        for (int index = first; index < this.transformers.Count && !this.links[index].IsClosed; index++)
        {
            this.running = index;
            this.transformers[index].EndOfStream(this.context, this.links[index + 1]);
        }

        this.failure?.RestoreTo(this).Throw();
    }

    /// <summary>What a verb, or the writer (its position is the number of verbs), failed with.</summary>
    /// <param name="Exception">The failure.</param>
    /// <param name="Verb">The verb's position.</param>
    /// <param name="Context">The context of the record it failed on.</param>
    private sealed record Failure(ExceptionDispatchInfo Exception, int Verb, RecordContext Context)
    {
        /// <summary>Puts the chain back where it failed, so that the verbs after that point can be ended.</summary>
        /// <param name="chain">The chain.</param>
        /// <returns>The failure to throw.</returns>
        public ExceptionDispatchInfo RestoreTo(MillerChain chain)
        {
            chain.running = this.Verb;
            chain.context = this.Context;
            return this.Exception;
        }
    }

    /// <summary>The way into one verb or the writer: a record emitted here is given to it.</summary>
    /// <param name="chain">The chain.</param>
    /// <param name="index">The verb's position.</param>
    /// <param name="take">Gives the verb a record.</param>
    private sealed class Link(MillerChain chain, int index, Action<MillerMap, RecordContext> take) : IRecordSink
    {
        /// <summary>Gets a value indicating whether the verb has failed: it is given nothing more.</summary>
        public bool IsClosed { get; private set; }

        public CancellationToken Cancellation => chain.cancellation;

        public void Emit(MillerMap record) => this.Emit(record, chain.context);

        public void Emit(MillerMap record, RecordContext context)
        {
            chain.cancellation.ThrowIfCancellationRequested();
            if (this.IsClosed)
            {
                return;
            }

            RecordContext outer = chain.context;
            int outerVerb = chain.running;
            chain.context = context;
            chain.running = index;
            try
            {
                if (RuntimeHelpers.TryEnsureSufficientExecutionStack())
                {
                    take(record, context);
                }
                else
                {
                    this.TakeOnFreshStack(record, context);
                }
            }
            catch (Exception exception) when (this.HoldsBack(exception))
            {
                this.IsClosed = true;
                chain.failure ??= new Failure(ExceptionDispatchInfo.Capture(exception), index, context);
            }

            chain.context = outer;
            chain.running = outerVerb;
        }

        public void EndStreamAs(RecordContext context) => chain.context = context;

        /// <summary>A verb after this one turns its own <see cref="DslNestingTooDeepException"/> into the end of the run, so one that arrives here is the chain's.</summary>
        /// <summary>Tells whether a failure waits for the rest of the batch: any after a <c>tee</c> or <c>split</c>, and a writer that stopped at a record.</summary>
        private bool HoldsBack(Exception exception) =>
            EndsTheRun(exception) && (chain.firstOutputVerb < index || exception is MillerStopException { IsDataError: true });

        private void TakeOnFreshStack(MillerMap record, RecordContext context)
        {
            try
            {
                DslCallStack.Run((Take: take, Record: record, Context: context), static step => step.Take(step.Record, step.Context));
            }
            catch (DslNestingTooDeepException exception)
            {
                throw new MillerStopException("mlr: the then chain is too long.\n", exception);
            }
        }
    }
}
