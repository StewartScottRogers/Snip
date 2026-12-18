namespace Snip.Miller.Verbs.Basic;

/// <summary>Miller's <c>tail</c> verb (<c>transformers/tail.go</c>): passes the last n records, or from the nth on with <c>-n +n</c>, optionally by group.</summary>
public static class TailVerb
{
    /// <summary>Gets <c>mlr tail --help</c>'s text, measured from mlr 6.24.0.</summary>
    public static string Usage { get; } = """
        Usage: mlr tail [options]
        Passes through the last n records, optionally by category.
        Options:
        -g {a,b,c} Optional group-by-field names for tail counts, e.g. a,b,c.
        -n {n}     Tail-count to print. Default 10. A leading '+' means start at the nth
                   record rather than print the last n: e.g. -n +3 passes through all
                   but the first 2 records, optionally by category.
        -h|--help  Show this message.

        """.ReplaceLineEndings("\n");

    /// <summary>Gets the verb's registration entry.</summary>
    public static BasicVerb Verb { get; } = new("tail", Usage, Parse);

    /// <summary>Parses <c>tail</c>'s flags.</summary>
    /// <param name="arguments">The command line after the program name, bundled flags split.</param>
    /// <param name="verbIndex">The index of <c>tail</c> in <paramref name="arguments"/>.</param>
    /// <returns>The transformer and where the flags end, or the help or error.</returns>
    public static VerbParse Parse(IReadOnlyList<string> arguments, int verbIndex) =>
        VerbArguments.Run(arguments, verbIndex, Usage, ParseFlags);

    private static VerbParse ParseFlags(VerbArguments flags)
    {
        long count = 10;
        bool fromStart = false;
        IReadOnlyList<string>? groupBy = null;
        while (flags.TryTakeFlag(out string flag))
        {
            switch (flag)
            {
                case "-n":
                    fromStart |= flags.Peek()?.StartsWith('+') == true;
                    count = flags.TakeInt(flag);
                    break;
                case "-g":
                    groupBy = flags.TakeList(flag);
                    break;
                default:
                    throw flags.NotRecognizedAfterUsage(flag);
            }
        }

        return flags.Parsed(new TailTransformer(count, fromStart, groupBy ?? []));
    }
}
