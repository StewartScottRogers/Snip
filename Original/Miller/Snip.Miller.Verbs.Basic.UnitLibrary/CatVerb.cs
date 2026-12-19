namespace Snip.Miller.Verbs.Basic;

/// <summary>Miller's <c>cat</c> verb (<c>transformers/cat.go</c>): passes records through, optionally numbered and with their file name or number.</summary>
public static class CatVerb
{
    /// <summary>Gets <c>mlr cat --help</c>'s text, measured from mlr 6.24.0.</summary>
    public static string Usage { get; } = """
        Usage: mlr cat [options]
        Passes input records directly to output. Most useful for format conversion.
        Options:
        -n          Prepend field "n" to each record with record-counter starting at 1.
        -N {name}   Prepend field {name} to each record with record-counter starting at
                    1.
        --start {n} First record to number (default 1).
        --step {n}  Number every {n}th record from --start (default 1). Other records
                    get an empty counter field.
        -g {a,b,c}  Optional group-by-field names for counters, e.g. a,b,c.
        --filename  Prepend current filename to each record.
        --filenum   Prepend current filenum (1-up) to each record.
        -h|--help   Show this message.
        --start and --step use field n unless -N supplies a name. With -g, numbering is per group.

        """.ReplaceLineEndings("\n");

    /// <summary>Gets the verb's registration entry.</summary>
    public static BasicVerb Verb { get; } = new("cat", Usage, Parse);

    /// <summary>Parses <c>cat</c>'s flags.</summary>
    /// <param name="arguments">The command line after the program name, bundled flags split.</param>
    /// <param name="verbIndex">The index of <c>cat</c> in <paramref name="arguments"/>.</param>
    /// <returns>The transformer and where the flags end, or the help or error.</returns>
    public static VerbParse Parse(IReadOnlyList<string> arguments, int verbIndex) =>
        VerbArguments.Run(arguments, verbIndex, Usage, ParseFlags);

    private static VerbParse ParseFlags(VerbArguments flags)
    {
        CatSettings settings = new();
        bool doCounters = false;
        while (flags.TryTakeFlag(out string flag))
        {
            doCounters |= ApplyFlag(flags, flag, settings);
        }

        if (doCounters && settings.CounterFieldName.Length == 0)
        {
            settings.CounterFieldName = "n";
        }

        return flags.Parsed(new CatTransformer(settings));
    }

    /// <summary>Applies one flag; <see langword="true"/> for <c>--start</c> and <c>--step</c>, which turn counters on.</summary>
    private static bool ApplyFlag(VerbArguments flags, string flag, CatSettings settings)
    {
        switch (flag)
        {
            case "-n":
                settings.CounterFieldName = "n";
                return false;
            case "-N":
                settings.CounterFieldName = flags.TakeString(flag);
                return false;
            case "--start":
                settings.CounterStart = TakePositive(flags, flag);
                return true;
            case "--step":
                settings.CounterStep = TakePositive(flags, flag);
                return true;
            case "-g":
                settings.GroupByFieldNames = flags.TakeList(flag);
                return false;
            case "--filename":
                settings.DoFileName = true;
                return false;
            case "--filenum":
                settings.DoFileNumber = true;
                return false;
            default:
                throw flags.NotRecognized(flag);
        }
    }

    private static long TakePositive(VerbArguments flags, string flag)
    {
        string text = flags.TakeString(flag);
        return VerbArguments.TryParseInt(text, out long value) && value >= 1
            ? value
            : throw flags.Error($"{flag} requires a positive integer, got {GoQuoting.Quote(text)}");
    }
}
