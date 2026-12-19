using Snip.Miller.Dsl.Evaluator;
using Snip.Miller.Options;
using Snip.Miller.Verbs.Join;

namespace Snip.Miller.VerbWiring;

/// <summary>What the verbs read as they are built: the main options and the seams <c>join</c>, <c>put</c> and <c>filter</c> reach through.</summary>
/// <param name="Options">The main options.</param>
/// <param name="ReadFile">Reads a file a main flag names.</param>
/// <param name="Dsl">The seams <c>put</c> and <c>filter</c> run against, one for the whole chain.</param>
/// <param name="LeftRecords">Reads <c>join</c>'s left file.</param>
internal sealed record MillerVerbSeams(MillerOptions Options, Func<string, MillerFileRead> ReadFile, DslVerbEnvironment Dsl, IJoinLeftRecordSource LeftRecords);
