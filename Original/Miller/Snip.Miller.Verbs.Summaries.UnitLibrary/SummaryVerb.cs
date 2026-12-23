namespace Snip.Miller.Verbs.Summaries;

/// <summary>mlr 6.24.0's <c>summary</c>: its flags, its usage and its catalogue entry (<c>pkg/transformers/summary.go</c>).</summary>
internal static class SummaryVerb
{
    private const string Name = "summary";

    private const string Usage =
        "Usage: mlr summary [options]\n" +
        "Show summary statistics about the input data.\n" +
        "\n" +
        "All summarizers:\n" +
        "  field_type      string, int, etc. -- if a column has mixed types, all encountered types are printed (see notes below)\n" +
        "  count           +1 for every instance of the field across all records in the input record stream\n" +
        "  null_count      count of field values either empty string or JSON null\n" +
        "  distinct_count  count of distinct values for the field\n" +
        "  mode            most-frequently-occurring value for the field\n" +
        "  sum             sum of field values\n" +
        "  mean            mean of the field values\n" +
        "  stddev          standard deviation of the field values\n" +
        "  var             variance of the field values\n" +
        "  skewness        skewness of the field values\n" +
        "  minlen          length of shortest string representation for the field\n" +
        "  maxlen          length of longest string representation for the field\n" +
        "  min             minimum field value\n" +
        "  p25             first-quartile field value\n" +
        "  median          median field value\n" +
        "  p75             third-quartile field value\n" +
        "  max             maximum field value\n" +
        "  iqr             interquartile range: p75 - p25\n" +
        "  lof             lower outer fence: p25 - 3.0 * iqr\n" +
        "  lif             lower inner fence: p25 - 1.5 * iqr\n" +
        "  uif             upper inner fence: p75 + 1.5 * iqr\n" +
        "  uof             upper outer fence: p75 + 3.0 * iqr\n" +
        "\n" +
        "Default summarizers:\n" +
        "  field_type count mean min max null_count distinct_count\n" +
        "\n" +
        "Notes:\n" +
        "* min, p25, median, p75, and max work for strings as well as numbers\n" +
        "* Distinct-counts are computed on string representations -- so 4.1 and 4.10 are counted as distinct here.\n" +
        "* If the mode is not unique in the input data, the first-encountered value is reported as the mode.\n" +
        "* A field_type of \"int-string\", \"empty-string\", etc. means the column contains values of mixed types --\n" +
        "  all types encountered are printed, hyphen-joined, in the order first encountered.\n" +
        "\n" +
        "Options:\n" +
        "-a {mean,sum,etc.} Use only the specified summarizers.\n" +
        "-x {mean,sum,etc.} Use all summarizers except the specified ones.\n" +
        "--all              Use all available summarizers.\n" +
        "--transpose        Show output with field names as column names.\n" +
        "-h|--help          Show this message.\n";

    private static readonly Dictionary<string, VerbFlagHandler<Settings>> Flags = new(StringComparer.Ordinal)
    {
        ["-a"] = (settings, flag, cursor) => TakeSummarizers(cursor, flag, "summarizer", names => settings.Summarizers = names),
        ["-x"] = (settings, flag, cursor) => TakeSummarizers(cursor, flag, "exclude summarizer", names => settings.Summarizers = [.. FieldSummary.AllSummarizers.Except(names)]),
        ["--all"] = (settings, _, _) =>
        {
            settings.Summarizers = FieldSummary.AllSummarizers;
            return null;
        },
        ["--transpose"] = (settings, _, _) =>
        {
            settings.Transpose = true;
            return null;
        },
    };

    /// <summary>Gets the verb's catalogue entry.</summary>
    public static VerbEntry Entry { get; } = new(Name, Usage, Parse);

    private static VerbParseResult Parse(IReadOnlyList<string> arguments, int verbIndex)
    {
        VerbArgumentCursor cursor = new(Name, arguments, verbIndex);
        Settings settings = new();
        return VerbFlagLoop.Run(cursor, settings, Flags, Usage)
            ?? VerbParseResult.Parsed(cursor.Index, surroundings => Construct(settings, surroundings));
    }

    private static SummaryTransformer Construct(Settings settings, VerbSurroundings surroundings)
    {
        // Whatever order the flags name them in, mlr shows them in its own.
        string[] summarizers = [.. FieldSummary.AllSummarizers.Intersect(settings.Summarizers)];
        QuartileSpread spread = new(surroundings);
        return new SummaryTransformer(summarizers, () => new FieldSummary(summarizers, spread), settings.Transpose);
    }

    /// <summary>Takes a flag's list of summarizers, refusing the first that mlr does not have.</summary>
    private static VerbParseResult? TakeSummarizers(VerbArgumentCursor cursor, string flag, string description, Action<IReadOnlyList<string>> store)
    {
        IReadOnlyList<string> names = [];
        VerbParseResult? stop = cursor.TakeNames(flag, value => names = value);
        if (stop is not null)
        {
            return stop;
        }

        string? unknown = names.FirstOrDefault(name => !FieldSummary.AllSummarizers.Contains(name));
        if (unknown is not null)
        {
            return cursor.Error($"{description} \"{unknown}\" not found");
        }

        store(names);
        return null;
    }

    private sealed class Settings
    {
        public IReadOnlyList<string> Summarizers { get; set; } = ["field_type", "count", "null_count", "distinct_count", "mean", "min", "max"];

        public bool Transpose { get; set; }
    }
}
