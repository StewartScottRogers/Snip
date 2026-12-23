namespace Snip.Miller.Verbs.Output;

/// <summary>The verbs that write files or start a command.</summary>
public static class OutputVerbCatalogue
{
    /// <summary>Gets the verbs.</summary>
    public static IReadOnlyList<OutputVerbEntry> Verbs { get; } =
    [
        SplitVerb.Entry,
        TeeVerb.Entry,
    ];
}
