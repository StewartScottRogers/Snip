namespace Snip.Miller.Verbs.Basic;

/// <summary>Miller's <c>uniq</c> verb (<c>transformers/uniq.go</c>): distinct values of fields, or distinct records, with or without counts.</summary>
public static class UniqVerb
{
    /// <summary>Gets <c>mlr uniq --help</c>'s text, measured from mlr 6.24.0.</summary>
    public static string Usage { get; } = """
        Usage: mlr uniq [options]
        Prints distinct values for specified field names. With -c, same as
        count-distinct. For uniq, -f is a synonym for -g. Output fields are
        written in the order in which they are named with -g or -f, not in the
        order in which they appear in the input records.
        To deduplicate records by one or more fields while keeping all other
        fields, use head: e.g. "mlr head -n 1 -g hash" keeps the first record
        for each distinct value of the hash field, with all fields intact.

        Options:
        -g {d,e,f} Group-by field names for uniq counts.
        -f {d,e,f} Synonym for -g.
        -x {a,b,c} Field names to exclude for uniq; use each record's other fields
                   instead.
        -c         Show repeat counts in addition to unique values.
        -n         Show only the number of distinct values.
        -o {name}  Field name for output count. Default "count".
        -a         Output each unique record only once. Incompatible with -g. With -c,
                   produces unique records, with repeat counts for each. With -n,
                   produces only one record which is the unique-record count. With
                   neither -c nor -n, produces unique records.
        -h|--help  Show this message.

        """.ReplaceLineEndings("\n");

    /// <summary>Gets the verb's registration entry.</summary>
    public static BasicVerb Verb { get; } = new("uniq", Usage, Parse);

    /// <summary>Parses <c>uniq</c>'s flags.</summary>
    /// <param name="arguments">The command line after the program name, bundled flags split.</param>
    /// <param name="verbIndex">The index of <c>uniq</c> in <paramref name="arguments"/>.</param>
    /// <returns>The transformer and where the flags end, or the help or error.</returns>
    public static VerbParse Parse(IReadOnlyList<string> arguments, int verbIndex) =>
        VerbArguments.Run(arguments, verbIndex, Usage, ParseFlags);

    private static VerbParse ParseFlags(VerbArguments flags)
    {
        UniqSettings settings = new();
        while (flags.TryTakeFlag(out string flag))
        {
            ApplyFlag(flags, flag, settings);
        }

        if (settings.WholeRecords)
        {
            CheckWholeRecords(flags, settings);
            return flags.Parsed(new UniqRecordsTransformer(settings));
        }

        return settings.FieldNames is null
            ? throw flags.Error("-g or -x field names required")
            : flags.Parsed(new UniqFieldsTransformer(settings));
    }

    private static void ApplyFlag(VerbArguments flags, string flag, UniqSettings settings)
    {
        switch (flag)
        {
            case "-g" or "-f" or "-x":
                settings.FieldNames = flags.TakeList(flag);
                settings.InvertFieldNames |= flag == "-x";
                break;
            case "-c":
                settings.ShowCounts = true;
                break;
            case "-n":
                settings.ShowDistinctCountOnly = true;
                break;
            case "-o":
                settings.OutputFieldName = flags.TakeString(flag);
                break;
            case "-a":
                settings.WholeRecords = true;
                break;
            default:
                throw flags.NotRecognized(flag);
        }
    }

    private static void CheckWholeRecords(VerbArguments flags, UniqSettings settings)
    {
        if (settings.FieldNames is not null)
        {
            throw flags.Error("-a (uniqify entire records) is incompatible with -g/-x");
        }

        if (settings.ShowCounts && settings.ShowDistinctCountOnly)
        {
            throw flags.Error("-c and -n are mutually exclusive with -a");
        }
    }
}
