namespace Snip.Miller.Verbs.Fields;

/// <summary>mlr 6.24.0's <c>regularize</c>: its usage and its catalogue entry (<c>pkg/transformers/regularize.go</c>).</summary>
internal static class RegularizeVerb
{
    // Miller's own text; the verb does not sort, but gives records with the same names the order of the first of them.
    private const string Usage =
        "Usage: mlr regularize [options]\n" +
        "Outputs records sorted lexically ascending by keys.\n" +
        "Options:\n" +
        "-h|--help Show this message.\n";

    /// <summary>Gets the verb's catalogue entry.</summary>
    public static VerbEntry Entry { get; } = FlaglessVerb.Entry("regularize", Usage, _ => new RegularizeTransformer());
}
