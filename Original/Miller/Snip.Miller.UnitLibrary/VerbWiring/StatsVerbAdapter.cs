using Snip.Miller.Options;
using Snip.Miller.Verbs.Stats;
using StatsOutcome = Snip.Miller.Verbs.Stats.VerbParseOutcome;

namespace Snip.Miller.VerbWiring;

/// <summary>One of <c>Snip.Miller.Verbs.Stats</c>'s verbs (stats1, stats2, count, count-distinct, merge-fields, top, step).</summary>
/// <param name="registration">The verb's registration.</param>
internal sealed class StatsVerbAdapter(StatsVerbRegistration registration) : IMillerVerb
{
    /// <inheritdoc/>
    public string Name => registration.Name;

    /// <inheritdoc/>
    public string Usage => registration.UsageText;

    /// <inheritdoc/>
    public MillerVerbAnswer Scan(IReadOnlyList<string> arguments, int verbIndex, Func<string, MillerFileRead> readFile) =>
        this.Answer(registration.ParseFlags(arguments, verbIndex));

    /// <inheritdoc/>
    public MillerVerbAnswer Build(IReadOnlyList<string> arguments, MillerVerbSeams seams) =>
        this.Answer(registration.ParseFlags(arguments, 0));

    private MillerVerbAnswer Answer(StatsOutcome outcome)
    {
        if (outcome.IsHelpRequest)
        {
            return MillerVerbAnswer.Help(registration.UsageText);
        }

        return outcome.ErrorMessage is null
            ? MillerVerbAnswer.Ran(outcome.NextArgumentIndex, outcome.Transformer)
            : MillerVerbAnswer.Failed(outcome.ErrorMessage, outcome.ExitCode);
    }
}
