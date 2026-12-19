using Snip.Miller.Options;
using Snip.Miller.Records;
using Snip.Miller.Verbs.Reshape;
using ReshapeOutcome = Snip.Miller.Verbs.Reshape.VerbParseOutcome;

namespace Snip.Miller.VerbWiring;

/// <summary>
/// One of <c>Snip.Miller.Verbs.Reshape</c>'s verbs (reshape, nest, unsparsify, fill-down, fill-empty, sec2gmt), which
/// parse first and construct their transformer in a second step, as mlr does.
/// </summary>
/// <param name="entry">The verb's catalogue entry.</param>
internal sealed class ReshapeVerbAdapter(ReshapeVerbEntry entry) : IMillerVerb
{
    private static readonly VerbConstructionOptions OctalInference = new() { InferType = text => MillerValue.InferFromText(text, leadingZeroIsOctal: true) };

    /// <inheritdoc/>
    public string Name => entry.Name;

    /// <inheritdoc/>
    public string Usage => entry.Usage;

    /// <inheritdoc/>
    public MillerVerbAnswer Scan(IReadOnlyList<string> arguments, int verbIndex, Func<string, MillerFileRead> readFile) =>
        Answer(entry.Parse(arguments, verbIndex));

    /// <inheritdoc/>
    public MillerVerbAnswer Build(IReadOnlyList<string> arguments, MillerVerbSeams seams)
    {
        VerbParseResult parse = entry.Parse(arguments, 0);
        VerbConstructionOptions options = seams.Options.TypeInference == MillerTypeInference.OctalAsInt ? OctalInference : VerbConstructionOptions.Default;
        try
        {
            return MillerVerbAnswer.Ran(parse.NextArgumentIndex, parse.Construct(options));
        }
        catch (VerbConstructionException exception)
        {
            return MillerVerbAnswer.Failed(exception.Message);
        }
    }

    private static MillerVerbAnswer Answer(VerbParseResult parse) => parse.Outcome switch
    {
        ReshapeOutcome.Parsed => MillerVerbAnswer.Ran(parse.NextArgumentIndex, null),
        ReshapeOutcome.HelpRequested => MillerVerbAnswer.Help(parse.StandardOutput),
        _ => MillerVerbAnswer.Failed(parse.StandardError),
    };
}
