using Snip.Miller.Options;
using Snip.Miller.Records;

namespace Snip.Miller.VerbWiring;

/// <summary>
/// Miller's <c>nothing</c> verb (<c>transformers/nothing.go</c>): drops every record. Small enough to live with the
/// wiring; its help and error are measured from mlr 6.24.0 (an unknown flag writes the usage, then the message, on
/// standard error).
/// </summary>
internal sealed class NothingVerb : IMillerVerb, IRecordTransformer
{
    /// <inheritdoc/>
    public string Name => "nothing";

    /// <inheritdoc/>
    public string Usage => """
        Usage: mlr nothing [options]
        Drops all input records. Useful for testing, or after tee/print/etc. have
        produced other output.
        Options:
        -h|--help Show this message.

        """.ReplaceLineEndings("\n");

    /// <inheritdoc/>
    public MillerVerbAnswer Scan(IReadOnlyList<string> arguments, int verbIndex, Func<string, MillerFileRead> readFile)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        int index = verbIndex + 1;
        return IsFlag(arguments, index) ? this.Flag(arguments[index]) : MillerVerbAnswer.Ran(index, this);
    }

    /// <inheritdoc/>
    public MillerVerbAnswer Build(IReadOnlyList<string> arguments, MillerVerbSeams seams) => this.Scan(arguments, 0, seams.ReadFile);

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }

    private static bool IsFlag(IReadOnlyList<string> arguments, int index) =>
        index < arguments.Count && arguments[index].StartsWith('-') && arguments[index] != "--";

    private MillerVerbAnswer Flag(string flag) => flag is "-h" or "--help"
        ? MillerVerbAnswer.Help(this.Usage)
        : MillerVerbAnswer.Failed($"{this.Usage}mlr nothing: option \"{flag}\" not recognized");
}
