namespace Snip.Miller.Verbs.Records;

/// <summary>Every verb this library has ported, one line each. A line here is all it takes to reach a verb from <c>snip data</c>, its help and <c>snip --ai-help</c>.</summary>
public static class RecordsVerbCatalogue
{
    /// <summary>Gets the verbs.</summary>
    public static IReadOnlyList<VerbEntry> Verbs { get; } =
    [
        CheckVerb.Entry,
        DecimateVerb.Entry,
        GapVerb.Entry,
        GrepVerb.Entry,
        GroupByVerb.Entry,
        GroupLikeVerb.Entry,
        RepeatVerb.Entry,
        SeqgenVerb.Entry,
        SkipTrivialRecordsVerb.Entry,
        TacVerb.Entry,
    ];
}
