using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

/// <summary>mlr 6.24.0's <c>unsparsify</c>: its flags, its usage and its registration entry.</summary>
internal static class UnsparsifyVerb
{
    /// <summary>The verb's name.</summary>
    public const string Name = "unsparsify";

    /// <summary>What <c>mlr unsparsify --help</c> prints.</summary>
    public const string Usage =
        "Usage: mlr unsparsify [options]\n" +
        "Prints records with the union of field names over all input records.\n" +
        "For field names absent in a given record but present in others, fills in\n" +
        "a value. This verb retains all input before producing any output.\n" +
        "Options:\n" +
        "--fill-with {filler string} What to fill absent fields with. Defaults to the\n" +
        "                            empty string.\n" +
        "-f {a,b,c}                  Specify field names to be operated on; others are\n" +
        "                            not modified and operation is streaming.\n" +
        "--from-header               Operate on the field names from the header line of\n" +
        "                            the current input file; others are not modified and\n" +
        "                            operation is streaming. Use this with --ragged to\n" +
        "                            fill in the trailing fields of data lines which are\n" +
        "                            shorter than the header line. Applies to CSV, TSV,\n" +
        "                            CSV-lite, PPRINT, and markdown input, and does\n" +
        "                            nothing for input formats without a header line. Can\n" +
        "                            be used with -f.\n" +
        "--only-header               Stream records with exactly the fields in each input\n" +
        "                            header, in header order. Fill missing fields and\n" +
        "                            discard extra fields. Uses the reader's field names,\n" +
        "                            including implicit headers. Has no effect on formats\n" +
        "                            without headers. Incompatible with -f.\n" +
        "-h|--help                   Show this message.\n" +
        "Example: if the input is two records, one being 'a=1,b=2' and the other\n" +
        "being 'b=3,c=4', then the output is the two records 'a=1,b=2,c=' and\n" +
        "'a=,b=3,c=4'.\n" +
        "Example: if the CSV input has header line 'a,b,c' and data lines '1,2' and\n" +
        "'4,5,6', then 'mlr --csv --ragged unsparsify --from-header' gives 'a,b,c',\n" +
        "'1,2,', and '4,5,6'.\n";

    private static readonly Dictionary<string, VerbOptionHandler<State>> Handlers = new(StringComparer.Ordinal)
    {
        ["--fill-with"] = (state, option, cursor) => cursor.TakeValue(option, value => state.FillText = value),
        ["-f"] = (state, option, cursor) => cursor.TakeList(option, names => state.FieldNames = names),
        ["--from-header"] = (state, _, _) => SetFromHeader(state, onlyHeader: false),
        ["--only-header"] = (state, _, _) => SetFromHeader(state, onlyHeader: true),
    };

    /// <summary>Gets the verb's registration entry.</summary>
    public static ReshapeVerbEntry Entry { get; } = new(Name, Usage, Parse);

    /// <summary>Parses <c>unsparsify</c>'s flags.</summary>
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

        if (state.OnlyHeader && state.FieldNames is not null)
        {
            return VerbParseResult.Failed("mlr unsparsify: --only-header and -f cannot be used together");
        }

        return VerbParseResult.Parsed(cursor.Index, _ => Construct(state));
    }

    private static IRecordTransformer Construct(State state)
    {
        MillerValue filler = MillerValue.FromString(state.FillText);
        if (state.FieldNames is null && !state.FromHeader)
        {
            return new UnsparsifyAllTransformer(filler);
        }

        return new UnsparsifyStreamingTransformer(filler, state.FieldNames ?? [], state.FromHeader, state.OnlyHeader);
    }

    private static string? SetFromHeader(State state, bool onlyHeader)
    {
        state.FromHeader = true;
        state.OnlyHeader |= onlyHeader;
        return null;
    }

    private sealed class State
    {
        public string FillText { get; set; } = string.Empty;

        public List<string>? FieldNames { get; set; }

        public bool FromHeader { get; set; }

        public bool OnlyHeader { get; set; }
    }
}
