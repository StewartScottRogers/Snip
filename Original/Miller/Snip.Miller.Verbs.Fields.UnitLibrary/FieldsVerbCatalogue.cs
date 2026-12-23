namespace Snip.Miller.Verbs.Fields;

/// <summary>Every verb this library has ported, one line each. A line here is all it takes to reach a verb from <c>snip data</c>, its help and <c>snip --ai-help</c>.</summary>
public static class FieldsVerbCatalogue
{
    /// <summary>Gets the verbs.</summary>
    public static IReadOnlyList<VerbEntry> Verbs { get; } =
    [
        AltkvVerb.Entry,
        CaseVerb.Entry,
        RegularizeVerb.Entry,
        RemoveEmptyColumnsVerb.Entry,
        SortWithinRecordsVerb.Entry,
        SparsifyVerb.Entry,
        TemplateVerb.Entry,
        UnspaceVerb.Entry,
    ];
}
