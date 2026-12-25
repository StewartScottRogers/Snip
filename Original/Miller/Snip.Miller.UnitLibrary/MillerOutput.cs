using Snip.Cancellation;
using Snip.Miller.Dsl.Evaluator;

namespace Snip.Miller;

/// <summary>
/// Standard output and standard error as mlr 6.24.0 writes them. Records, the DSL's <c>print</c> text and passed comments
/// (<see cref="MillerPassedCommentOutput"/>) go down one ordered stream, held as Miller holds a batch of 500 records: written when a batch ends or the stream ends, and lost
/// when a fatal error stops the run first. A verb such as <c>repeat</c> can make any amount of output from one batch, so
/// what is held is also written once it reaches <see cref="LargestHeldLength"/>. Standard error is
/// written at once.
/// </summary>
/// <param name="output">Standard output.</param>
/// <param name="error">Standard error.</param>
/// <param name="recordOutput">Where the ordered stream goes instead of standard output: with <c>-I</c>, the file's new content.</param>
/// <param name="cancellation">Stops whatever writes to the ordered stream, such as a writer that lays out a whole table at the end.</param>
internal sealed class MillerOutput(TextWriter output, TextWriter error, TextWriter? recordOutput = null, CancellationToken cancellation = default) : IDslTextOutput
{
    /// <summary>How many characters may be held before they are written although the batch goes on.</summary>
    internal const int LargestHeldLength = 16 * 1024 * 1024;

    private bool heldHasEnded;

    /// <summary>Gets the text held for standard output, or for the file <c>-I</c> rewrites: records, print text and passed comments, in order.</summary>
    public StringWriter Held { get; } = new CancellableStringWriter(cancellation);

    /// <summary>Gets standard output itself, for what Miller writes at once (<c>put -v</c>, <c>fmtnum</c>'s complaint about a format).</summary>
    public TextWriter Direct => output;

    /// <summary>Gets standard error.</summary>
    public TextWriter Error => error;

    /// <summary>Gets the field names <c>unflatten</c> has warned about: mlr warns about each once a run, whichever verb or auto-unflatten meets it first.</summary>
    public ISet<string> WarnedUnflattenNames { get; } = new HashSet<string>(StringComparer.Ordinal);

    /// <summary>Ends the ordered stream: what is held stays, and <c>print</c> text that comes later is dropped, as mlr's writer takes nothing after a data error.</summary>
    public void EndHeld() => this.heldHasEnded = true;

    /// <summary>Writes what is held to standard output, or to the file <c>-I</c> rewrites.</summary>
    public void WriteHeld()
    {
        (recordOutput ?? output).Write(this.Held.ToString());
        this.Held.GetStringBuilder().Clear();
    }

    /// <summary>Writes what is held if it has reached <see cref="LargestHeldLength"/>, so that memory stays bounded.</summary>
    public void WriteHeldWhenLarge()
    {
        if (this.Held.GetStringBuilder().Length >= LargestHeldLength)
        {
            this.WriteHeld();
        }
    }

    /// <summary>Drops what is held, as a fatal error loses the batch in flight.</summary>
    public void DropHeld() => this.Held.GetStringBuilder().Clear();

    /// <inheritdoc/>
    public void WriteStandardOutput(string text)
    {
        if (this.heldHasEnded)
        {
            return;
        }

        this.Held.Write(text);
        this.WriteHeldWhenLarge();
    }

    /// <inheritdoc/>
    public void WriteStandardOutputAheadOfRecords(string text) => output.Write(text);

    /// <inheritdoc/>
    public void WriteStandardError(string text) => error.Write(text);
}
