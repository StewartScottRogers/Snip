using Snip.Miller.Dsl.Evaluator.Verbs;
using Snip.Miller.Options;

namespace Snip.Miller.VerbWiring;

/// <summary>
/// <c>put</c> or <c>filter</c>, from <c>Snip.Miller.Dsl.Evaluator</c>. The scan only walks the flags and takes the
/// expression (<see cref="DslVerbScanner"/>); the program is read, parsed and printed when the verb is built, as mlr does.
/// </summary>
/// <param name="verb">The verb.</param>
internal sealed class DslVerbAdapter(DslVerb verb) : IMillerVerb
{
    /// <inheritdoc/>
    public string Name => verb.Name;

    /// <inheritdoc/>
    public string Usage => verb.Usage;

    /// <inheritdoc/>
    public MillerVerbAnswer Scan(IReadOnlyList<string> arguments, int verbIndex, Func<string, MillerFileRead> readFile) =>
        new DslVerbScanner(verb, arguments, verbIndex, readFile).Scan();

    /// <inheritdoc/>
    public MillerVerbAnswer Build(IReadOnlyList<string> arguments, MillerVerbSeams seams)
    {
        DslVerbParse parse = verb.Parse(arguments, 0, seams.Dsl);
        return parse.Outcome == DslVerbParseOutcome.Parsed
            ? MillerVerbAnswer.Ran(parse.End, parse.Transformer, parse.StandardOutputText, parse.StandardErrorText)
            : MillerVerbAnswer.Stopped(parse.StandardOutputText, parse.StandardErrorText, parse.ExitCode);
    }
}
