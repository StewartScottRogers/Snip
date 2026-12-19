using Snip.Miller.Verbs.Stats.Count;
using Snip.Miller.Verbs.Stats.CountDistinct;
using Snip.Miller.Verbs.Stats.MergeFields;
using Snip.Miller.Verbs.Stats.Stats1;
using Snip.Miller.Verbs.Stats.Stats2;
using Snip.Miller.Verbs.Stats.Step;
using Snip.Miller.Verbs.Stats.Top;

namespace Snip.Miller.Verbs.Stats;

/// <summary>
/// Every verb this library ports from mlr 6.24.0, for the command's wiring to enumerate: count,
/// count-distinct, merge-fields, stats1, stats2, step and top.
/// </summary>
public static class StatsVerbCatalogue
{
    /// <summary>Gets the registrations, one per verb, in alphabetical order.</summary>
    public static IReadOnlyList<StatsVerbRegistration> Registrations { get; } =
    [
        CountVerb.Registration,
        CountDistinctVerb.Registration,
        MergeFieldsVerb.Registration,
        Stats1Verb.Registration,
        Stats2Verb.Registration,
        StepVerb.Registration,
        TopVerb.Registration,
    ];
}
