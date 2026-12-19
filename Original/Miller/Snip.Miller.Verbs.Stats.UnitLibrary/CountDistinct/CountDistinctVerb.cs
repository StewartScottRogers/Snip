using Snip.Miller.Verbs.Stats.Parsing;

namespace Snip.Miller.Verbs.Stats.CountDistinct;

/// <summary>Registers <c>mlr count-distinct</c>.</summary>
internal static class CountDistinctVerb
{
    /// <summary>Gets the verb's registration.</summary>
    public static StatsVerbRegistration Registration { get; } = new("count-distinct", CountDistinctUsage.Text, (arguments, verbIndex) => VerbFlagParser.Parse(arguments, verbIndex, new CountDistinctFlags()));
}
