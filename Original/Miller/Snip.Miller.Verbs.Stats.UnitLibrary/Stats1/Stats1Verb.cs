using Snip.Miller.Verbs.Stats.Parsing;

namespace Snip.Miller.Verbs.Stats.Stats1;

/// <summary>Registers <c>mlr stats1</c>.</summary>
internal static class Stats1Verb
{
    /// <summary>Gets the verb's registration.</summary>
    public static StatsVerbRegistration Registration { get; } = new("stats1", Stats1Usage.Text, (arguments, verbIndex) => VerbFlagParser.Parse(arguments, verbIndex, new Stats1Flags()));
}
