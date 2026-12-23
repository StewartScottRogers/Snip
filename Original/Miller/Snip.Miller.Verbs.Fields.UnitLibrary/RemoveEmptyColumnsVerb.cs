namespace Snip.Miller.Verbs.Fields;

/// <summary>mlr 6.24.0's <c>remove-empty-columns</c>: its usage and its catalogue entry (<c>pkg/transformers/remove_empty_columns.go</c>).</summary>
internal static class RemoveEmptyColumnsVerb
{
    private const string Usage =
        "Usage: mlr remove-empty-columns [options]\n" +
        "Omits fields which are empty on every input row. Non-streaming.\n" +
        "Options:\n" +
        "-h|--help Show this message.\n";

    /// <summary>Gets the verb's catalogue entry.</summary>
    public static VerbEntry Entry { get; } = FlaglessVerb.Entry("remove-empty-columns", Usage, _ => new RemoveEmptyColumnsTransformer());
}
