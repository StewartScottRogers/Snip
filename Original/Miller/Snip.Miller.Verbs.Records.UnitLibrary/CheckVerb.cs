namespace Snip.Miller.Verbs.Records;

/// <summary>mlr 6.24.0's <c>check</c>: its usage and its catalogue entry (<c>pkg/transformers/check.go</c>).</summary>
internal static class CheckVerb
{
    private const string Usage =
        "Usage: mlr check [options]\n" +
        "Consumes records without printing any output,\n" +
        "with the exception that warnings are printed to stderr.\n" +
        "Useful for doing a well-formatted check on input data.\n" +
        "Current checks are:\n" +
        "* Data are parseable\n" +
        "* If any key is the empty string\n" +
        "Options:\n" +
        "-h|--help Show this message.\n";

    /// <summary>Gets the verb's catalogue entry.</summary>
    public static VerbEntry Entry { get; } = FlaglessVerb.Entry("check", Usage, surroundings => new CheckTransformer(surroundings.StandardError));
}
