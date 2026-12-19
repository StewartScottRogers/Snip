using Snip.Miller.Verbs.Stats.Parsing;

namespace Snip.Miller.Verbs.Stats.Stats2;

/// <summary>Registers <c>mlr stats2</c>.</summary>
internal static class Stats2Verb
{
    /// <summary>Gets the verb's registration.</summary>
    public static StatsVerbRegistration Registration { get; } = new("stats2", Stats2Usage.Text, (arguments, verbIndex) => VerbFlagParser.Parse(arguments, verbIndex, new Stats2Flags()));
}
