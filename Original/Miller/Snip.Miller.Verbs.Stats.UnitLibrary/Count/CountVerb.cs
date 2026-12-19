using Snip.Miller.Verbs.Stats.Parsing;

namespace Snip.Miller.Verbs.Stats.Count;

/// <summary>Registers <c>mlr count</c>.</summary>
internal static class CountVerb
{
    /// <summary>Gets the verb's registration.</summary>
    public static StatsVerbRegistration Registration { get; } = new("count", CountUsage.Text, (arguments, verbIndex) => VerbFlagParser.Parse(arguments, verbIndex, new CountFlags()));
}
