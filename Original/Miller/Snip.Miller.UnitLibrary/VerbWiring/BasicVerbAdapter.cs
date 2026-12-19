using Snip.Miller.Options;
using Snip.Miller.Verbs.Basic;

namespace Snip.Miller.VerbWiring;

/// <summary>One of <c>Snip.Miller.Verbs.Basic</c>'s verbs (cat, head, tail, cut, having-fields, label, rename, reorder, sort, uniq).</summary>
/// <param name="verb">The verb.</param>
internal sealed class BasicVerbAdapter(BasicVerb verb) : IMillerVerb
{
    /// <inheritdoc/>
    public string Name => verb.Name;

    /// <inheritdoc/>
    public string Usage => verb.Usage;

    /// <inheritdoc/>
    public MillerVerbAnswer Scan(IReadOnlyList<string> arguments, int verbIndex, Func<string, MillerFileRead> readFile) =>
        this.Answer(verb.Parse(arguments, verbIndex));

    /// <inheritdoc/>
    public MillerVerbAnswer Build(IReadOnlyList<string> arguments, MillerVerbSeams seams) => this.Answer(verb.Parse(arguments, 0));

    private MillerVerbAnswer Answer(VerbParse parse) => parse.Outcome switch
    {
        VerbParseOutcome.Parsed => MillerVerbAnswer.Ran(parse.End, parse.Transformer),
        VerbParseOutcome.HelpRequested => MillerVerbAnswer.Help(verb.Usage),
        _ => MillerVerbAnswer.Failed(parse.ErrorText!, parse.ExitCode),
    };
}
