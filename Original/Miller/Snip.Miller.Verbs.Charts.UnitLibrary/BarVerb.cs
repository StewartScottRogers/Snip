namespace Snip.Miller.Verbs.Charts;

/// <summary>mlr 6.24.0's <c>bar</c>: its flags, its usage and its catalogue entry (<c>pkg/transformers/bar.go</c>).</summary>
internal static class BarVerb
{
    private const string Name = "bar";

    private const string Usage =
        "Usage: mlr bar [options]\n" +
        "Replaces a numeric field with a number of asterisks, allowing for cheesy\n" +
        "bar plots. These align best with --opprint or --oxtab output format.\n" +
        "Options:\n" +
        "-f {a,b,c}     Field names to convert to bars.\n" +
        "--lo {lo}      Lower-limit value for min-width bar: default '0.000000'.\n" +
        "--hi {hi}      Upper-limit value for max-width bar: default '100.000000'.\n" +
        "-w {n}         Bar-field width: default '40'.\n" +
        "--auto         Automatically computes limits, ignoring --lo and --hi. Holds all\n" +
        "               records in memory before producing any output.\n" +
        "-c {character} Fill character: default '*'.\n" +
        "-x {character} Out-of-bounds character: default '#'.\n" +
        "-b {character} Blank character: default '.'.\n" +
        "-h|--help      Show this message.\n" +
        "Nominally the fill, out-of-bounds, and blank characters will be strings of length 1.\n" +
        "However you can make them all longer if you so desire.\n";

    private static readonly Dictionary<string, VerbFlagHandler<Settings>> Flags = new(StringComparer.Ordinal)
    {
        ["-f"] = (settings, flag, cursor) => cursor.TakeNames(flag, names => settings.FieldNames = names),
        ["--lo"] = (settings, _, cursor) => cursor.TakeFloat(number => settings.Low = number),
        ["--hi"] = (settings, _, cursor) => cursor.TakeFloat(number => settings.High = number),
        ["-w"] = (settings, _, cursor) => cursor.TakeInt(number => settings.Width = number),
        ["-c"] = (settings, flag, cursor) => cursor.TakeText(flag, text => settings.Fill = text),
        ["-x"] = (settings, flag, cursor) => cursor.TakeText(flag, text => settings.OutOfBounds = text),
        ["-b"] = (settings, flag, cursor) => cursor.TakeText(flag, text => settings.Blank = text),
        ["--auto"] = (settings, _, _) => settings.WithLimitsFromTheData(),
    };

    /// <summary>Gets the verb's catalogue entry.</summary>
    public static VerbEntry Entry { get; } = new(Name, Usage, Parse);

    private static VerbParseResult Parse(IReadOnlyList<string> arguments, int verbIndex)
    {
        VerbArgumentCursor cursor = new(Name, arguments, verbIndex);
        Settings settings = new();
        VerbParseResult? stop = VerbFlagLoop.Run(cursor, settings, Flags, Usage);
        if (stop is not null)
        {
            return stop;
        }

        return settings.FieldNames is { } fieldNames
            ? VerbParseResult.Parsed(cursor.Index, surroundings => Construct(fieldNames, settings, surroundings))
            : cursor.Error("-f field names required");
    }

    private static IRecordTransformer Construct(IReadOnlyList<string> fieldNames, Settings settings, VerbSurroundings surroundings)
    {
        BarDrawing drawing = new(settings.Width, settings.Fill, settings.OutOfBounds, settings.Blank);
        return settings.TakesLimitsFromTheData
            ? new AutoBarTransformer(fieldNames, drawing, surroundings.FindFunction("fmtnum", 2))
            : new BarTransformer(fieldNames, settings.Low, settings.High, drawing);
    }

    private sealed class Settings
    {
        public IReadOnlyList<string>? FieldNames { get; set; }

        public double Low { get; set; }

        public double High { get; set; } = 100;

        public long Width { get; set; } = 40;

        public string Fill { get; set; } = "*";

        public string OutOfBounds { get; set; } = "#";

        public string Blank { get; set; } = ".";

        public bool TakesLimitsFromTheData { get; private set; }

        public VerbParseResult? WithLimitsFromTheData()
        {
            this.TakesLimitsFromTheData = true;
            return null;
        }
    }
}
