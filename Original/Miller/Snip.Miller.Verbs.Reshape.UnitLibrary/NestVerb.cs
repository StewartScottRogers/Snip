namespace Snip.Miller.Verbs.Reshape;

/// <summary>mlr 6.24.0's <c>nest</c>: its flags, its usage and its registration entry.</summary>
internal static class NestVerb
{
    /// <summary>The verb's name.</summary>
    public const string Name = "nest";

    /// <summary>What <c>mlr nest --help</c> prints; a flag error prints it to stderr before the message.</summary>
    public const string Usage =
        "Usage: mlr nest [options]\n" +
        "Explodes specified field values into separate fields/records, or reverses this.\n" +
        "Options:\n" +
        "--explode            Explode field values into separate fields/records. One of\n" +
        "                     --explode or --implode is required.\n" +
        "--implode            Reverse of --explode. One of --explode or --implode is\n" +
        "                     required.\n" +
        "--values             Operate on field values. One of --values or --pairs is\n" +
        "                     required.\n" +
        "--pairs              Operate on field key-value pairs. One of --values or\n" +
        "                     --pairs is required.\n" +
        "--across-records     Explode/implode across records. One of --across-records or\n" +
        "                     --across-fields is required.\n" +
        "--across-fields      Explode/implode across fields. One of --across-records or\n" +
        "                     --across-fields is required.\n" +
        "-f {field name}      Required field name to operate on.\n" +
        "-r {field names}     Regular expression for field names. With --explode, operate\n" +
        "                     on each match. With --implode --values --across-fields,\n" +
        "                     join nonempty matching values in record order.\n" +
        "-o {field name}      Output field for --implode --values --across-fields -r.\n" +
        "                     Defaults to the pattern text.\n" +
        "--nested-fs {string} Field separator for nested values. Defaults to \";\".\n" +
        "--nested-ps {string} Pair separator for nested key-value pairs. Defaults to \":\".\n" +
        "--evar {string}      Shorthand for --explode --values --across-records\n" +
        "                     --nested-fs {string}.\n" +
        "--ivar {string}      Shorthand for --implode --values --across-records\n" +
        "                     --nested-fs {string}.\n" +
        "-h|--help            Show this message.\n" +
        "Please use \"mlr --usage-separator-options\" for information on specifying separators.\n" +
        "\n" +
        "Examples:\n" +
        "\n" +
        "  mlr nest --explode --values --across-records -f x\n" +
        "  with input record \"x=a;b;c,y=d\" produces output records\n" +
        "    \"x=a,y=d\"\n" +
        "    \"x=b,y=d\"\n" +
        "    \"x=c,y=d\"\n" +
        "  Use --implode to do the reverse.\n" +
        "\n" +
        "  mlr nest --explode --values --across-fields -f x\n" +
        "  with input record \"x=a;b;c,y=d\" produces output records\n" +
        "    \"x_1=a,x_2=b,x_3=c,y=d\"\n" +
        "  Use --implode to do the reverse.\n" +
        "\n" +
        "  mlr nest --explode --pairs --across-records -f x\n" +
        "  with input record \"x=a:1;b:2;c:3,y=d\" produces output records\n" +
        "    \"a=1,y=d\"\n" +
        "    \"b=2,y=d\"\n" +
        "    \"c=3,y=d\"\n" +
        "\n" +
        "  mlr nest --explode --pairs --across-fields -f x\n" +
        "  with input record \"x=a:1;b:2;c:3,y=d\" produces output records\n" +
        "    \"a=1,b=2,c=3,y=d\"\n" +
        "\n" +
        "Notes:\n" +
        "* With --pairs, --implode doesn't make sense since the original field name has\n" +
        "  been lost.\n" +
        "* The combination \"--implode --values --across-records\" is non-streaming:\n" +
        "  no output records are produced until all input records have been read. In\n" +
        "  particular, this means it won't work in `tail -f` contexts. But all other flag\n" +
        "  combinations result in streaming (`tail -f` friendly) data processing.\n" +
        "  If input is coming from `tail -f`, be sure to use `--records-per-batch 1`.\n" +
        "* It's up to you to ensure that the nested-fs is distinct from your data's IFS:\n" +
        "  e.g. by default the former is semicolon and the latter is comma.\n" +
        "See also mlr reshape.\n";

    private static readonly Dictionary<string, VerbOptionHandler<NestSettings>> Handlers = new(StringComparer.Ordinal)
    {
        ["-f"] = (state, option, cursor) => cursor.TakeValue(option, name => state.FieldName = name),
        ["-r"] = (state, option, cursor) => cursor.TakeValue(option, pattern => state.UseRegex(pattern)),
        ["-o"] = (state, option, cursor) => TakeOutputName(state, option, cursor),
        ["--explode"] = (state, _, _) => state.Explode(true),
        ["-e"] = (state, _, _) => state.Explode(true),
        ["--implode"] = (state, _, _) => state.Explode(false),
        ["-i"] = (state, _, _) => state.Explode(false),
        ["--values"] = (state, _, _) => state.Pairs(false),
        ["-v"] = (state, _, _) => state.Pairs(false),
        ["--pairs"] = (state, _, _) => state.Pairs(true),
        ["-p"] = (state, _, _) => state.Pairs(true),
        ["--across-fields"] = (state, _, _) => state.AcrossFields(true),
        ["-F"] = (state, _, _) => state.AcrossFields(true),
        ["--across-records"] = (state, _, _) => state.AcrossFields(false),
        ["-R"] = (state, _, _) => state.AcrossFields(false),
        ["--nested-fs"] = (state, option, cursor) => cursor.TakeValue(option, separator => state.NestedFieldSeparator = separator),
        ["-S"] = (state, option, cursor) => cursor.TakeValue(option, separator => state.NestedFieldSeparator = separator),
        ["--nested-ps"] = (state, option, cursor) => cursor.TakeValue(option, separator => state.NestedPairSeparator = separator),
        ["-P"] = (state, option, cursor) => cursor.TakeValue(option, separator => state.NestedPairSeparator = separator),
        ["--evar"] = (state, option, cursor) => cursor.TakeValue(option, separator => state.TakeValuesAcrossRecords(separator, explode: true)),
        ["--ivar"] = (state, option, cursor) => cursor.TakeValue(option, separator => state.TakeValuesAcrossRecords(separator, explode: false)),
    };

    /// <summary>Gets the verb's registration entry.</summary>
    public static ReshapeVerbEntry Entry { get; } = new(Name, Usage, Parse);

    /// <summary>Parses <c>nest</c>'s flags.</summary>
    /// <param name="arguments">The whole argument list.</param>
    /// <param name="verbIndex">The index of the verb's name.</param>
    /// <returns>The parse result.</returns>
    public static VerbParseResult Parse(IReadOnlyList<string> arguments, int verbIndex)
    {
        VerbArgumentCursor cursor = new(Name, arguments, verbIndex);
        NestSettings settings = new();
        VerbParseResult? stop = VerbFlagLoop.Run(cursor, settings, Handlers, Usage, Usage);
        if (stop is not null)
        {
            return stop;
        }

        settings.ApplyShorthands();
        string? error = settings.Validate();
        return error is not null
            ? VerbParseResult.Failed(error)
            : VerbParseResult.Parsed(cursor.Index, _ => NestTransformers.Make(settings));
    }

    private static string? TakeOutputName(NestSettings state, string option, VerbArgumentCursor cursor)
    {
        string? outputName = null;
        string? error = cursor.TakeValue(option, name => outputName = name);
        if (error is not null)
        {
            return error;
        }

        if (outputName!.Length == 0)
        {
            return "mlr nest: -o requires a nonempty output field name";
        }

        state.OutputName = outputName;
        return null;
    }
}
