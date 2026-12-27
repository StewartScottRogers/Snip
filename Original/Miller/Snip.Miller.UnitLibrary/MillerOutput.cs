using Snip.Miller.Dsl.Evaluator;

namespace Snip.Miller;

/// <summary>
/// Standard output and standard error as mlr 6.24.0 writes them. Records, the DSL's <c>print</c> text and passed comments
/// (<see cref="MillerPassedCommentOutput"/>) go down one ordered stream, held as Miller holds a batch of 500 records: written when a batch ends or the verbs have ended, and lost
/// when a fatal error stops the run first. A verb such as <c>repeat</c> can make any amount of output from one batch, so
/// what is held is also written once it reaches <see cref="MillerHeldText.LargestHeldLength"/> (ADR-0446). Standard error is
/// written at once.
/// </summary>
/// <param name="output">Standard output.</param>
/// <param name="error">Standard error.</param>
/// <param name="recordOutput">Where the ordered stream goes instead of standard output: with <c>-I</c>, the file's new content.</param>
/// <param name="cancellation">Stops whatever writes to the ordered stream, such as a writer that lays out a whole table at the end.</param>
internal sealed class MillerOutput(TextWriter output, TextWriter error, TextWriter? recordOutput = null, CancellationToken cancellation = default) : IDslTextOutput
{
    private readonly TextWriter directOutput = output;
    private readonly TextWriter messages = error;
    private bool heldHasEnded;

    /// <summary>Gets standard error for what the user's program writes (<c>eprint</c>, <c>edump</c>, redirects to <c>stderr</c>), which keeps every character.</summary>
    public TextWriter ProgramError { get; init; } = error;

    /// <summary>Gets standard output for a message Miller writes on it at once (<c>fmtnum</c>'s complaint about a format, which quotes it).</summary>
    public TextWriter DirectMessages { get; init; } = output;

    /// <summary>Gets the text held for standard output, or for the file <c>-I</c> rewrites: records, print text and passed comments, in order.</summary>
    public MillerHeldText Held { get; } = new(recordOutput ?? output, cancellation);

    /// <summary>Gets standard error for Miller's own messages.</summary>
    public TextWriter Error => this.messages;

    /// <summary>Gets the field names <c>unflatten</c> has warned about: mlr warns about each once a run, whichever verb or auto-unflatten meets it first.</summary>
    public ISet<string> WarnedUnflattenNames { get; } = new HashSet<string>(StringComparer.Ordinal);

    /// <summary>Ends the ordered stream: what is held stays, and <c>print</c> text that comes later is dropped, as mlr's writer takes nothing after a data error.</summary>
    public void EndHeld() => this.heldHasEnded = true;

    /// <summary>Writes what is held to standard output, or to the file <c>-I</c> rewrites.</summary>
    public void WriteHeld() => this.Held.WriteOut();

    /// <summary>Drops what is held, as a fatal error loses the batch in flight.</summary>
    public void DropHeld() => this.Held.Drop();

    /// <inheritdoc/>
    public void WriteStandardOutput(string text)
    {
        if (!this.heldHasEnded)
        {
            this.Held.Write(text);
        }
    }

    /// <inheritdoc/>
    public void WriteStandardOutputAheadOfRecords(string text) => this.directOutput.Write(text);

    /// <inheritdoc/>
    public void WriteStandardError(string text) => this.ProgramError.Write(text);

    /// <inheritdoc/>
    public void WriteErrorMessage(string text) => this.messages.Write(text);
}
