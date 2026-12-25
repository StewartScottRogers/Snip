namespace Snip.Miller.Dsl.Evaluator.Runtime;

/// <summary>
/// What a running Miller program reads and writes (<c>pkg/runtime/state.go</c>): the current
/// record and its context, the out-of-stream variables, the filter condition, the locals, and the
/// regex captures of the last <c>=~</c> in each function call.
/// </summary>
internal sealed class DslState
{
    private readonly List<IReadOnlyList<string>?> captureFrames = [null];

    /// <summary>Initializes a new instance of the <see cref="DslState"/> class.</summary>
    /// <param name="environment">The seams.</param>
    public DslState(DslVerbEnvironment environment)
    {
        this.Environment = environment;
        this.Text = new DslValueText(environment.Functions, environment.FunctionContext);
        this.Locals = new DslLocalStack(this.Text);
    }

    /// <summary>Gets the seams.</summary>
    public DslVerbEnvironment Environment { get; }

    /// <summary>Gets the value-text writer for messages and <c>print</c>.</summary>
    public DslValueText Text { get; }

    /// <summary>Gets the local-variable stack.</summary>
    public DslLocalStack Locals { get; }

    /// <summary>Gets the out-of-stream variables (<c>@*</c>).</summary>
    public MillerMap Oosvars { get; } = new();

    /// <summary>Gets the current record, or <see langword="null"/> in <c>begin</c> and <c>end</c> blocks.</summary>
    public MillerMap? Record { get; private set; }

    /// <summary>Gets the current record's context, or the stream's in <c>begin</c> and <c>end</c> blocks.</summary>
    public RecordContext Context { get; private set; } = new() { RecordNumber = 0, FileRecordNumber = 0, FileName = "(stdin)", FileNumber = 0 };

    /// <summary>
    /// Gets or sets the filter condition the last bare boolean (in <c>filter</c>) or <c>filter</c>
    /// statement (in <c>put</c>) set. It starts as JSON null and is never reset between records.
    /// </summary>
    public MillerValue FilterCondition { get; set; } = MillerValue.Null;

    /// <summary>Gets a value indicating whether <c>-z</c> asked for strict mode: reading an absent value stops the program.</summary>
    public bool StrictMode { get; init; }

    /// <summary>Gives absent for a read that found nothing, or stops the program in strict mode, as Go's <c>StrictModeCheck</c>.</summary>
    /// <param name="description">What was read, as mlr names it: <c>$x</c>, <c>@y</c>, <c>local variable z</c>.</param>
    /// <returns>Absent.</returns>
    /// <exception cref="MillerDslException">Strict mode is on; mlr exits at once, losing the batch of output in flight.</exception>
    public MillerValue AbsentRead(string description) =>
        this.StrictMode ? throw new MillerDslException($"mlr: {description} is absent and strict mode was requested.\n") : MillerValue.Absent;

    /// <summary>
    /// Gets or sets where <c>emit</c> statements send their records: the verb's output, ahead of the
    /// current record. The transformer sets it before running any block.
    /// </summary>
    public IRecordSink? RecordSink { get; set; }

    /// <summary>Stops the program when the run is cancelled, which <see cref="RecordSink"/> knows.</summary>
    /// <exception cref="OperationCanceledException">The run is cancelled.</exception>
    public void ThrowIfCancelled() => this.RecordSink!.Cancellation.ThrowIfCancellationRequested();

    /// <summary>Sends a record an <c>emit</c> statement made into the record stream.</summary>
    /// <param name="record">The record.</param>
    public void EmitRecord(MillerMap record) => this.RecordSink!.Emit(record);

    /// <summary>Moves to a record (or to none, for <c>begin</c> and <c>end</c>), clearing the current captures.</summary>
    /// <param name="record">The record, or <see langword="null"/>.</param>
    /// <param name="context">The record's or the stream's context.</param>
    public void Update(MillerMap? record, RecordContext context)
    {
        this.Record = record;
        this.Context = context;
        this.captureFrames[^1] = null;
    }

    /// <summary>Keeps the captures of the last <c>=~</c> or <c>!=~</c> for <c>"\1"</c> in later strings.</summary>
    /// <param name="captures">The ten captures, or <see langword="null"/> when no match was tried.</param>
    public void SetCaptures(IReadOnlyList<string>? captures) => this.captureFrames[^1] = captures;

    /// <summary>Gets the current captures.</summary>
    /// <returns>The ten captures, or <see langword="null"/> when no match was tried.</returns>
    public IReadOnlyList<string>? GetCaptures() => this.captureFrames[^1];

    /// <summary>Starts a function call's captures, none yet.</summary>
    public void PushCapturesFrame() => this.captureFrames.Add(null);

    /// <summary>Ends a function call's captures.</summary>
    public void PopCapturesFrame() => this.captureFrames.RemoveAt(this.captureFrames.Count - 1);
}
