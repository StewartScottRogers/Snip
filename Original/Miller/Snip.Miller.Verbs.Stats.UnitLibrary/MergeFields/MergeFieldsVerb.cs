using Snip.Miller.Verbs.Stats.Parsing;

namespace Snip.Miller.Verbs.Stats.MergeFields;

/// <summary>Registers <c>mlr merge-fields</c>.</summary>
internal static class MergeFieldsVerb
{
    /// <summary>Gets the verb's registration.</summary>
    public static StatsVerbRegistration Registration { get; } = new("merge-fields", MergeFieldsUsage.Text, (arguments, verbIndex) => VerbFlagParser.Parse(arguments, verbIndex, new MergeFieldsFlags()));
}
