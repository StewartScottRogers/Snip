namespace Snip.Miller.Verbs.Basic;

/// <summary>Miller's <c>label</c> verb (<c>transformers/label.go</c>): renames the first n fields of each record.</summary>
public static class LabelVerb
{
    /// <summary>Gets <c>mlr label --help</c>'s text, measured from mlr 6.24.0.</summary>
    public static string Usage { get; } = """
        Usage: mlr label [options] {new1,new2,new3,...}
        Given n comma-separated names, renames the first n fields of each record to
        have the respective name. (Fields past the nth are left with their original
        names.) Particularly useful with --inidx or --implicit-csv-header, to give
        useful names to otherwise integer-indexed fields.

        Options:
        -h|--help Show this message.

        """.ReplaceLineEndings("\n");

    /// <summary>Gets the verb's registration entry.</summary>
    public static BasicVerb Verb { get; } = new("label", Usage, Parse);

    /// <summary>Parses <c>label</c>'s flags and its list of new names.</summary>
    /// <param name="arguments">The command line after the program name, bundled flags split.</param>
    /// <param name="verbIndex">The index of <c>label</c> in <paramref name="arguments"/>.</param>
    /// <returns>The transformer and where its arguments end, or the help or error.</returns>
    public static VerbParse Parse(IReadOnlyList<string> arguments, int verbIndex) =>
        VerbArguments.Run(arguments, verbIndex, Usage, ParseFlags);

    private static VerbParse ParseFlags(VerbArguments flags)
    {
        if (flags.TryTakeFlag(out string flag))
        {
            throw flags.NotRecognized(flag);
        }

        string names = flags.Peek() ?? throw flags.Error("field names required");
        flags.Skip();
        IReadOnlyList<string> newNames = VerbArguments.SplitList(names);
        HashSet<string> seen = new(StringComparer.Ordinal);
        foreach (string name in newNames.Where(name => !seen.Add(name)))
        {
            throw flags.Error($"labels must be unique; got duplicate \"{name}\"");
        }

        return flags.Parsed(new LabelTransformer(newNames));
    }
}
