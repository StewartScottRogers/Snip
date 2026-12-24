using Snip.Miller.Options;
using Snip.Miller.Verbs.Join;

namespace Snip.Miller.VerbWiring;

/// <summary><c>join</c>, from <c>Snip.Miller.Verbs.Join</c>: its left-file flags go through the main flag table, and its left file through the formats.</summary>
internal sealed class JoinVerbAdapter : IMillerVerb
{
    /// <inheritdoc/>
    public string Name => JoinVerb.Name;

    /// <inheritdoc/>
    public string Usage => JoinUsage.Text;

    /// <inheritdoc/>
    public MillerVerbAnswer Scan(IReadOnlyList<string> arguments, int verbIndex, Func<string, MillerFileRead> readFile)
    {
        MillerJoinLeftFileFormat leftFileFormat = new(readFile);
        return Answer(JoinVerb.Parse(arguments, verbIndex, leftFileFormat), null) with
        {
            DisablesCommands = leftFileFormat.DisablesCommands,
            TypeInference = leftFileFormat.TypeInference,
            Colours = leftFileFormat.Colours,
        };
    }

    /// <inheritdoc/>
    public MillerVerbAnswer Build(IReadOnlyList<string> arguments, MillerVerbSeams seams) =>
        Answer(JoinVerb.Parse(arguments, 0, new MillerJoinLeftFileFormat(seams.ReadFile)), seams.MakeLeftRecords());

    private static MillerVerbAnswer Answer(JoinParse parse, IJoinLeftRecordSource? leftRecords) => parse.Outcome switch
    {
        JoinParseOutcome.Parsed => MillerVerbAnswer.Ran(parse.End, leftRecords is null ? null : JoinVerb.CreateTransformer(parse.Options!, leftRecords)),
        JoinParseOutcome.HelpRequested => MillerVerbAnswer.Help(JoinUsage.Text),
        _ => MillerVerbAnswer.Failed(parse.ErrorMessage!),
    };
}
