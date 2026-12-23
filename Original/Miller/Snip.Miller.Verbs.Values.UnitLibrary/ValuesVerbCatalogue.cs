namespace Snip.Miller.Verbs.Values;

/// <summary>Every verb this library has ported, one line each. A line here is all it takes to reach a verb from <c>snip data</c>, its help and <c>snip --ai-help</c>.</summary>
public static class ValuesVerbCatalogue
{
    /// <summary>Gets the verbs.</summary>
    public static IReadOnlyList<VerbEntry> Verbs { get; } =
    [
        SubstitutionVerbs.Sub,
        SubstitutionVerbs.Gsub,
        SubstitutionVerbs.Ssub,
        CleanWhitespaceVerb.Entry,
        FormatValuesVerb.Entry,
        Sec2GmtDateVerb.Entry,
        Latin1Verbs.Latin1ToUtf8,
        Latin1Verbs.Utf8ToLatin1,
    ];
}
