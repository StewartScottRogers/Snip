using Snip.Miller.Verbs.Stats.Parsing;

namespace Snip.Miller.Verbs.Stats.Top;

/// <summary>Registers <c>mlr top</c>.</summary>
internal static class TopVerb
{
    /// <summary>Gets the verb's registration.</summary>
    public static StatsVerbRegistration Registration { get; } = new("top", TopUsage.Text, (arguments, verbIndex) => VerbFlagParser.Parse(arguments, verbIndex, new TopFlags()));
}
