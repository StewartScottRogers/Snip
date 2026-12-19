using Snip.Miller.Verbs.Stats.Parsing;

namespace Snip.Miller.Verbs.Stats.Step;

/// <summary>Registers <c>mlr step</c>.</summary>
internal static class StepVerb
{
    /// <summary>Gets the verb's registration.</summary>
    public static StatsVerbRegistration Registration { get; } = new("step", StepUsage.Text, (arguments, verbIndex) => VerbFlagParser.Parse(arguments, verbIndex, new StepFlags()));
}
