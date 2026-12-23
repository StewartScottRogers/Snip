namespace Snip.Miller.Verbs.Records;

/// <summary>mlr 6.24.0's <c>group-like</c>: its usage and its catalogue entry (<c>pkg/transformers/group_like.go</c>).</summary>
internal static class GroupLikeVerb
{
    private const string Usage =
        "Usage: mlr group-like [options]\n" +
        "Outputs records in batches having identical field names.\n" +
        "Options:\n" +
        "-h|--help Show this message.\n";

    /// <summary>Gets the verb's catalogue entry. Names are told apart by their joined text, so one field <c>a,b</c> is like two fields <c>a</c> and <c>b</c>, as in mlr.</summary>
    public static VerbEntry Entry { get; } =
        FlaglessVerb.Entry("group-like", Usage, _ => new GroupingTransformer(record => string.Join(',', record.Names)));
}
