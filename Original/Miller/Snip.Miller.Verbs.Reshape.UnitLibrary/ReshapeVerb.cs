using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

/// <summary>mlr 6.24.0's <c>reshape</c>: its flags, its usage and its registration entry.</summary>
internal static class ReshapeVerb
{
    /// <summary>The verb's name.</summary>
    public const string Name = "reshape";

    /// <summary>What <c>mlr reshape --help</c> prints.</summary>
    public const string Usage =
        "Usage: mlr reshape [options]\n" +
        "Wide-to-long options:\n" +
        "  -i {input field names}   -o {key-field name,value-field name}\n" +
        "  -r {input field regex} -o {key-field name,value-field name}\n" +
        "  These pivot/reshape the input data such that the input fields are removed\n" +
        "  and separate records are emitted for each key/value pair.\n" +
        "  Note: if you have multiple regexes, please specify them using multiple -r,\n" +
        "  since regexes can contain commas within them.\n" +
        "  Note: this works with tail -f and produces output records for each input\n" +
        "  record seen.  If input is coming from `tail -f`, be sure to use\n" +
        "  `--records-per-batch 1`.\n" +
        "Long-to-wide options:\n" +
        "  -s {key-field name,value-field name}\n" +
        "  These pivot/reshape the input data to undo the wide-to-long operation.\n" +
        "  Note: this does not work with tail -f; it produces output records only after\n" +
        "  all input records have been read.\n" +
        "Options:\n" +
        "-i {input field names}               Input field names for wide-to-long reshape.\n" +
        "                                     Use with -o.\n" +
        "-r {input field regex}               Input field regex for wide-to-long reshape.\n" +
        "                                     May be repeated. Use with -o. If you have\n" +
        "                                     multiple regexes, please specify them using\n" +
        "                                     multiple -r, since regexes can contain\n" +
        "                                     commas within them.\n" +
        "-o {key-field name,value-field name} Output key-field and value-field names for\n" +
        "                                     wide-to-long reshape. Requires -i or -r.\n" +
        "-s {key-field name,value-field name} Key-field and value-field names for\n" +
        "                                     long-to-wide reshape.\n" +
        "-S                                   Sort the newly-created wide-field keys for\n" +
        "                                     long-to-wide reshape (-s). Lexically\n" +
        "                                     ascending by default; use -n for natural\n" +
        "                                     ordering. Without -S, new fields appear in\n" +
        "                                     order of first occurrence. Other\n" +
        "                                     (non-pivoted) fields keep their input\n" +
        "                                     order.\n" +
        "-n                                   With -S, sort the new wide-field keys\n" +
        "                                     naturally (e.g. 2 before 12) rather than\n" +
        "                                     lexically.\n" +
        "-h|--help                            Show this message.\n" +
        "\n" +
        "Examples:\n" +
        "\n" +
        "  Input file \"wide.txt\":\n" +
        "    time       X           Y\n" +
        "    2009-01-01 0.65473572  2.4520609\n" +
        "    2009-01-02 -0.89248112 0.2154713\n" +
        "    2009-01-03 0.98012375  1.3179287\n" +
        "\n" +
        "  mlr --pprint reshape -i X,Y -o item,value wide.txt\n" +
        "    time       item value\n" +
        "    2009-01-01 X    0.65473572\n" +
        "    2009-01-01 Y    2.4520609\n" +
        "    2009-01-02 X    -0.89248112\n" +
        "    2009-01-02 Y    0.2154713\n" +
        "    2009-01-03 X    0.98012375\n" +
        "    2009-01-03 Y    1.3179287\n" +
        "\n" +
        "  mlr --pprint reshape -r '[A-Z]' -o item,value wide.txt\n" +
        "    time       item value\n" +
        "    2009-01-01 X    0.65473572\n" +
        "    2009-01-01 Y    2.4520609\n" +
        "    2009-01-02 X    -0.89248112\n" +
        "    2009-01-02 Y    0.2154713\n" +
        "    2009-01-03 X    0.98012375\n" +
        "    2009-01-03 Y    1.3179287\n" +
        "\n" +
        "  Input file \"long.txt\":\n" +
        "    time       item value\n" +
        "    2009-01-01 X    0.65473572\n" +
        "    2009-01-01 Y    2.4520609\n" +
        "    2009-01-02 X    -0.89248112\n" +
        "    2009-01-02 Y    0.2154713\n" +
        "    2009-01-03 X    0.98012375\n" +
        "    2009-01-03 Y    1.3179287\n" +
        "\n" +
        "  mlr --pprint reshape -s item,value long.txt\n" +
        "    time       X           Y\n" +
        "    2009-01-01 0.65473572  2.4520609\n" +
        "    2009-01-02 -0.89248112 0.2154713\n" +
        "    2009-01-03 0.98012375  1.3179287\n" +
        "See also mlr nest.\n";

    private static readonly Dictionary<string, VerbOptionHandler<State>> Handlers = new(StringComparer.Ordinal)
    {
        ["-i"] = (state, option, cursor) => cursor.TakeList(option, names => state.InputFieldNames = names),
        ["-r"] = (state, option, cursor) => cursor.TakeValue(option, pattern => (state.InputFieldRegexes ??= []).Add(pattern)),
        ["-o"] = (state, option, cursor) => cursor.TakeList(option, names => state.OutputFieldNames = names),
        ["-s"] = (state, option, cursor) => cursor.TakeList(option, names => state.SplitOutFieldNames = names),
        ["-S"] = (state, _, _) => SetSortWideKeys(state),
        ["-n"] = (state, _, _) => SetNaturalSort(state),
    };

    /// <summary>Gets the verb's registration entry.</summary>
    public static ReshapeVerbEntry Entry { get; } = new(Name, Usage, Parse);

    /// <summary>Parses <c>reshape</c>'s flags.</summary>
    /// <param name="arguments">The whole argument list.</param>
    /// <param name="verbIndex">The index of the verb's name.</param>
    /// <returns>The parse result.</returns>
    public static VerbParseResult Parse(IReadOnlyList<string> arguments, int verbIndex)
    {
        VerbArgumentCursor cursor = new(Name, arguments, verbIndex);
        State state = new();
        VerbParseResult? stop = VerbFlagLoop.Run(cursor, state, Handlers, Usage, string.Empty);
        if (stop is not null)
        {
            return stop;
        }

        string? error = Validate(state);
        return error is not null
            ? VerbParseResult.Failed("mlr reshape: " + error)
            : VerbParseResult.Parsed(cursor.Index, _ => Construct(state));
    }

    private static string? Validate(State state)
    {
        if (state.NaturalSort && !state.SortWideKeys)
        {
            return "-n requires -S";
        }

        return state.SplitOutFieldNames is null ? ValidateWideToLong(state) : ValidateLongToWide(state.SplitOutFieldNames);
    }

    private static string? ValidateWideToLong(State state)
    {
        if (state.InputFieldNames is null && state.InputFieldRegexes is null)
        {
            return "-i or -r is required for wide-to-long";
        }

        if (state.OutputFieldNames is null)
        {
            return "-o is required for wide-to-long";
        }

        if (state.OutputFieldNames.Count != 2)
        {
            return "-o must have exactly 2 field names for wide-to-long";
        }

        return state.SortWideKeys ? "-S is only for long-to-wide reshape (-s)" : null;
    }

    private static string? ValidateLongToWide(List<string> splitOutFieldNames) =>
        splitOutFieldNames.Count != 2 ? "-s must have exactly 2 field names for long-to-wide" : null;

    private static IRecordTransformer Construct(State state)
    {
        if (state.SplitOutFieldNames is not null)
        {
            return new LongToWideTransformer(state.SplitOutFieldNames[0], state.SplitOutFieldNames[1], state.SortWideKeys, state.NaturalSort);
        }

        WideToLongFieldSelector selector = state.InputFieldRegexes is null
            ? WideToLongFieldSelector.ByName(state.InputFieldNames!)
            : WideToLongFieldSelector.ByRegex(state.InputFieldRegexes.Select(pattern => MillerRegex.Compile(Name, pattern)).ToArray());
        return new WideToLongTransformer(selector, state.OutputFieldNames![0], state.OutputFieldNames[1]);
    }

    private static string? SetSortWideKeys(State state)
    {
        state.SortWideKeys = true;
        return null;
    }

    private static string? SetNaturalSort(State state)
    {
        state.NaturalSort = true;
        return null;
    }

    private sealed class State
    {
        public List<string>? InputFieldNames { get; set; }

        public List<string>? InputFieldRegexes { get; set; }

        public List<string>? OutputFieldNames { get; set; }

        public List<string>? SplitOutFieldNames { get; set; }

        public bool SortWideKeys { get; set; }

        public bool NaturalSort { get; set; }
    }
}
