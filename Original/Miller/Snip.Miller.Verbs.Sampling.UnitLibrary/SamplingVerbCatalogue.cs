namespace Snip.Miller.Verbs.Sampling;

/// <summary>Every verb this library has ported, one line each. A line here is all it takes to reach a verb from <c>snip data</c>, its help and <c>snip --ai-help</c>.</summary>
public static class SamplingVerbCatalogue
{
    /// <summary>Gets the verbs.</summary>
    public static IReadOnlyList<VerbEntry> Verbs { get; } =
    [
        BootstrapVerb.Entry,
        SampleVerb.Entry,
        ShuffleVerb.Entry,
    ];
}
