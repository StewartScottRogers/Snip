namespace Snip.Miller.Verbs.Charts;

/// <summary>mlr 6.24.0's <c>histogram</c>: its flags, its usage and its catalogue entry (<c>pkg/transformers/histogram.go</c>).</summary>
internal static class HistogramVerb
{
    /// <summary>The most bins a histogram may have (ADR-0287).</summary>
    public const long MostBins = 1 << 20;

    private const string Name = "histogram";

    private const string Usage =
        "Just a histogram. Input values < lo or > hi are not counted.\n" +
        "Usage: mlr histogram [options]\n" +
        "Options:\n" +
        "-f {a,b,c}  Value-field names for histogram counts.\n" +
        "--lo {lo}   Histogram low value.\n" +
        "--hi {hi}   Histogram high value.\n" +
        "--nbins {n} Number of histogram bins. Defaults to 20.\n" +
        "--auto      Automatically computes limits, ignoring --lo and --hi. Holds all\n" +
        "            values in memory before producing any output.\n" +
        "-o {prefix} Prefix for output field name. Default: no prefix.\n" +
        "-s          Print a one-line Unicode sparkline per field instead of per-bin\n" +
        "            counts.\n" +
        "-h|--help   Show this message.\n" +
        "With -s, output is one record per value-field, with a sparkline field\n" +
        "instead of one record per bin.\n";

    private static readonly Dictionary<string, VerbFlagHandler<Settings>> Flags = new(StringComparer.Ordinal)
    {
        ["-f"] = (settings, flag, cursor) => cursor.TakeNames(flag, names => settings.FieldNames = names),
        ["--lo"] = (settings, _, cursor) => cursor.TakeFloat(number => settings.Low = number),
        ["--hi"] = (settings, _, cursor) => cursor.TakeFloat(number => settings.High = number),
        ["--nbins"] = (settings, _, cursor) => cursor.TakeInt(number => settings.BinCount = number),
        ["--auto"] = (settings, _, _) => settings.WithLimitsFromTheData(),
        ["-o"] = (settings, flag, cursor) => cursor.TakeText(flag, text => settings.OutputPrefix = text),
        ["-s"] = (settings, _, _) => settings.WithSparklines(),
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

        if (settings.FieldNames is not { } fieldNames)
        {
            return cursor.Error("-f field names required");
        }

        if (settings.BinCount <= 0)
        {
            return cursor.Error("number of bins must be positive");
        }

        return settings.Low == settings.High && !settings.TakesLimitsFromTheData
            ? cursor.Error("lo and hi must differ, or use --auto")
            : VerbParseResult.Parsed(cursor.Index, surroundings => Construct(fieldNames, settings, surroundings));
    }

    private static IRecordTransformer Construct(IReadOnlyList<string> fieldNames, Settings settings, VerbSurroundings surroundings)
    {
        if (settings.BinCount > MostBins)
        {
            throw new VerbStoppedException($"mlr histogram: --nbins {settings.BinCount} is more than {MostBins} bins, the most snip data makes.\n");
        }

        HistogramWriter writer = new(fieldNames, settings.OutputPrefix, settings.DrawsSparklines ? surroundings.FindFunction("sparkline", 1) : null);
        return settings.TakesLimitsFromTheData
            ? new AutoHistogramTransformer(fieldNames, settings.BinCount, writer)
            : new HistogramTransformer(fieldNames, new HistogramBins(fieldNames, settings.BinCount, settings.Low, settings.High), writer);
    }

    private sealed class Settings
    {
        public IReadOnlyList<string>? FieldNames { get; set; }

        public double Low { get; set; }

        public double High { get; set; }

        public long BinCount { get; set; } = 20;

        public string OutputPrefix { get; set; } = string.Empty;

        public bool TakesLimitsFromTheData { get; private set; }

        public bool DrawsSparklines { get; private set; }

        public VerbParseResult? WithLimitsFromTheData()
        {
            this.TakesLimitsFromTheData = true;
            return null;
        }

        public VerbParseResult? WithSparklines()
        {
            this.DrawsSparklines = true;
            return null;
        }
    }
}
