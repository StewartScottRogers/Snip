using Snip.Miller.Dsl.Evaluator;
using Snip.Miller.Options;
using Snip.Miller.Verbs.Join;

namespace Snip.Miller.VerbWiring;

/// <summary>What the verbs read as they are built: the main options and the seams the verbs reach through.</summary>
/// <param name="Options">The main options.</param>
/// <param name="ReadFile">Reads a file a main flag names.</param>
/// <param name="Dsl">The seams <c>put</c> and <c>filter</c> run against, one for the whole chain.</param>
/// <param name="LeftRecords">Reads <c>join</c>'s left file.</param>
/// <param name="Files">The files and folders <c>tee</c> and <c>split</c> write.</param>
/// <param name="StandardError">Where a verb warns while the run goes on.</param>
internal sealed record MillerVerbSeams(MillerOptions Options, Func<string, MillerFileRead> ReadFile, DslVerbEnvironment Dsl, IJoinLeftRecordSource LeftRecords, IMillerFiles Files, TextWriter StandardError)
{
    /// <summary>Gets the field names <c>unflatten</c> has warned about, shared by the whole run.</summary>
    public ISet<string> WarnedUnflattenNames { get; init; } = new HashSet<string>(StringComparer.Ordinal);
}
