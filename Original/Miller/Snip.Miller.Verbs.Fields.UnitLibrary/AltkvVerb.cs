namespace Snip.Miller.Verbs.Fields;

/// <summary>mlr 6.24.0's <c>altkv</c>: its usage and its catalogue entry (<c>pkg/transformers/altkv.go</c>).</summary>
internal static class AltkvVerb
{
    private const string Usage =
        "Usage: mlr altkv [options]\n" +
        "Given fields with values of the form a,b,c,d,e,f emits a=b,c=d,e=f pairs.\n" +
        "Options:\n" +
        "-h|--help Show this message.\n";

    /// <summary>Gets the verb's catalogue entry.</summary>
    public static VerbEntry Entry { get; } =
        FlaglessVerb.Entry("altkv", Usage, surroundings => new AltkvTransformer(new ValueText(surroundings)), writesUsageBeforeNotRecognized: true);
}
