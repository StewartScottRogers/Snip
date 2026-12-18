namespace Snip.Miller.Verbs.Basic;

/// <summary>Miller's <c>head</c> verb (<c>transformers/head.go</c>): passes the first n records, or all but the last n, optionally by group.</summary>
public static class HeadVerb
{
    /// <summary>Gets <c>mlr head --help</c>'s text, measured from mlr 6.24.0.</summary>
    public static string Usage { get; } = """
        Usage: mlr head [options]
        Passes through the first n records, optionally by category.
        Without -g, ceases consuming more input (i.e. is fast) when n records have been read.
        Options:
        -g {a,b,c} Optional group-by-field names for head counts, e.g. a,b,c.
        -n {n}     Head-count to print. Default 10. A negative count, e.g. -n -2, passes
                   through all but the last n records, optionally by category.
        -h|--help  Show this message.

        """.ReplaceLineEndings("\n");

    /// <summary>Gets the verb's registration entry.</summary>
    public static BasicVerb Verb { get; } = new("head", Usage, Parse);

    /// <summary>Parses <c>head</c>'s flags.</summary>
    /// <param name="arguments">The command line after the program name, bundled flags split.</param>
    /// <param name="verbIndex">The index of <c>head</c> in <paramref name="arguments"/>.</param>
    /// <returns>The transformer and where the flags end, or the help or error.</returns>
    public static VerbParse Parse(IReadOnlyList<string> arguments, int verbIndex) =>
        VerbArguments.Run(arguments, verbIndex, Usage, ParseFlags);

    private static VerbParse ParseFlags(VerbArguments flags)
    {
        long count = 10;
        IReadOnlyList<string>? groupBy = null;
        while (flags.TryTakeFlag(out string flag))
        {
            switch (flag)
            {
                case "-n":
                    count = flags.TakeInt(flag);
                    break;
                case "-g":
                    groupBy = flags.TakeList(flag);
                    break;
                default:
                    throw flags.NotRecognizedAfterUsage(flag);
            }
        }

        return flags.Parsed(new HeadTransformer(count, groupBy));
    }
}
