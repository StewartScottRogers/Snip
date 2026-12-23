namespace Snip.Miller.Verbs.Records;

/// <summary>mlr 6.24.0's <c>tac</c>: its usage and its catalogue entry (<c>pkg/transformers/tac.go</c>).</summary>
internal static class TacVerb
{
    private const string Usage =
        "Usage: mlr tac [options]\n" +
        "Prints records in reverse order from the order in which they were encountered.\n" +
        "Options:\n" +
        "-h|--help Show this message.\n";

    /// <summary>Gets the verb's catalogue entry.</summary>
    public static VerbEntry Entry { get; } = FlaglessVerb.Entry("tac", Usage, _ => new TacTransformer());
}
