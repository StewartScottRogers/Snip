namespace Snip.Miller.Verbs.Reshape;

/// <summary>mlr 6.24.0's <c>sec2gmt</c> verb: its flags, its usage and its registration entry.</summary>
internal static class Sec2GmtVerb
{
    /// <summary>The verb's name.</summary>
    public const string Name = "sec2gmt";

    /// <summary>What <c>mlr sec2gmt --help</c> prints.</summary>
    public const string Usage =
        "Usage: mlr sec2gmt [options] {comma-separated list of field names}\n" +
        "Replaces a numeric field representing seconds since the epoch with the\n" +
        "corresponding GMT timestamp; leaves non-numbers as-is. This is nothing\n" +
        "more than a keystroke-saver for the sec2gmt function:\n" +
        "  mlr sec2gmt time1,time2\n" +
        "is the same as\n" +
        "  mlr put '$time1 = sec2gmt($time1); $time2 = sec2gmt($time2)'\n" +
        "Options:\n" +
        "-1        Format seconds with 1 decimal place.\n" +
        "-2        Format seconds with 2 decimal places.\n" +
        "-3        Format seconds with 3 decimal places.\n" +
        "-4        Format seconds with 4 decimal places.\n" +
        "-5        Format seconds with 5 decimal places.\n" +
        "-6        Format seconds with 6 decimal places.\n" +
        "-7        Format seconds with 7 decimal places.\n" +
        "-8        Format seconds with 8 decimal places.\n" +
        "-9        Format seconds with 9 decimal places.\n" +
        "--millis  Input numbers are treated as milliseconds since the epoch.\n" +
        "--micros  Input numbers are treated as microseconds since the epoch.\n" +
        "--nanos   Input numbers are treated as nanoseconds since the epoch.\n" +
        "-h|--help Show this message.\n";

    private static readonly Dictionary<string, VerbOptionHandler<State>> Handlers = MakeHandlers();

    /// <summary>Gets the verb's registration entry.</summary>
    public static ReshapeVerbEntry Entry { get; } = new(Name, Usage, Parse);

    /// <summary>Parses <c>sec2gmt</c>'s flags and then its comma-separated field names.</summary>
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

        if (cursor.AtEnd)
        {
            return VerbParseResult.Failed("mlr sec2gmt: field names required");
        }

        List<string> fieldNames = VerbArgumentCursor.SplitOnCommas(cursor.Current);
        cursor.Advance();
        return VerbParseResult.Parsed(cursor.Index, _ => new Sec2GmtTransformer(fieldNames, state.UnitsPerSecond, state.DecimalPlaces));
    }

    private static Dictionary<string, VerbOptionHandler<State>> MakeHandlers()
    {
        Dictionary<string, VerbOptionHandler<State>> handlers = new(StringComparer.Ordinal)
        {
            ["--millis"] = (state, _, _) => SetUnits(state, 1_000),
            ["--micros"] = (state, _, _) => SetUnits(state, 1_000_000),
            ["--nanos"] = (state, _, _) => SetUnits(state, 1_000_000_000),
        };
        for (int places = 1; places <= 9; places++)
        {
            int placesHere = places;
            handlers["-" + places.ToString(System.Globalization.CultureInfo.InvariantCulture)] = (state, _, _) => SetPlaces(state, placesHere);
        }

        return handlers;
    }

    private static string? SetUnits(State state, long unitsPerSecond)
    {
        state.UnitsPerSecond = unitsPerSecond;
        return null;
    }

    private static string? SetPlaces(State state, int places)
    {
        state.DecimalPlaces = places;
        return null;
    }

    private sealed class State
    {
        public long UnitsPerSecond { get; set; } = 1;

        public int DecimalPlaces { get; set; }
    }
}
