namespace Snip.Miller.Verbs.Tallies;

/// <summary>
/// mlr 6.24.0's <c>most-frequent</c> and <c>least-frequent</c>, which differ only in direction: their flags, usages and
/// catalogue entries (<c>pkg/transformers/most_or_least_frequent.go</c>).
/// </summary>
internal static class FrequencyVerbs
{
    private const string MostFrequentUsage =
        "Usage: mlr most-frequent [options]\n" +
        "Shows the most frequently occurring distinct values for specified field names.\n" +
        "The first entry is the statistical mode; the remaining are runners-up.\n" +
        "Options:\n" +
        "-f {a,b,c} One or more comma-separated field names to group by. Required flag.\n" +
        "-n {count} Maximum number of results to output. Optional flag defaulting to 10.\n" +
        "-b         Suppress counts; show only field values.\n" +
        "-o {name}  Field name for output count. Default \"count\".\n" +
        "-h|--help  Show this message.\n" +
        "See also \"mlr least-frequent\".\n";

    private const string LeastFrequentUsage =
        "Usage: mlr least-frequent [options]\n" +
        "Shows the least frequently occurring distinct values for specified field names.\n" +
        "The first entry is the statistical anti-mode; the remaining are runners-up.\n" +
        "Options:\n" +
        "-f {a,b,c} One or more comma-separated field names to group by. Required flag.\n" +
        "-n {count} Maximum number of results to output. Optional flag defaulting to 10.\n" +
        "-b         Suppress counts; show only field values.\n" +
        "-o {name}  Field name for output count. Default \"count\".\n" +
        "-h|--help  Show this message.\n" +
        "See also \"mlr most-frequent\".\n";

    private static readonly Dictionary<string, VerbFlagHandler<Settings>> Flags = new(StringComparer.Ordinal)
    {
        ["-f"] = (settings, flag, cursor) => cursor.TakeNames(flag, names => settings.FieldNames = names),
        ["-n"] = (settings, _, cursor) => cursor.TakeInt(count => settings.MaximumGroups = count),
        ["-b"] = (settings, _, _) => settings.WithoutCounts(),
        ["-o"] = (settings, flag, cursor) => cursor.TakeText(flag, name => settings.CountFieldName = name),
    };

    /// <summary>Gets the catalogue entry of <c>most-frequent</c>.</summary>
    public static VerbEntry MostFrequent { get; } = Entry("most-frequent", MostFrequentUsage, sortFlags: "nrv");

    /// <summary>Gets the catalogue entry of <c>least-frequent</c>.</summary>
    public static VerbEntry LeastFrequent { get; } = Entry("least-frequent", LeastFrequentUsage, sortFlags: "nv");

    private static VerbEntry Entry(string name, string usage, string sortFlags) =>
        new(name, usage, (arguments, verbIndex) => Parse(new VerbArgumentCursor(name, arguments, verbIndex), usage, sortFlags));

    private static VerbParseResult Parse(VerbArgumentCursor cursor, string usage, string sortFlags)
    {
        Settings settings = new();
        VerbParseResult? stop = VerbFlagLoop.Run(cursor, settings, Flags, usage);
        if (stop is not null)
        {
            return stop;
        }

        return settings.FieldNames is { } fieldNames
            ? VerbParseResult.Parsed(cursor.Index, surroundings => Construct(fieldNames, settings, sortFlags, surroundings))
            : cursor.Error("-f field names required");
    }

    private static FrequencyTransformer Construct(IReadOnlyList<string> fieldNames, Settings settings, string sortFlags, VerbSurroundings surroundings)
    {
        VerbBuiltInFunction sort = surroundings.FindFunction("sort", 2);
        MillerValue flags = MillerValue.FromString(sortFlags);
        return new FrequencyTransformer(
            fieldNames,
            settings.MaximumGroups,
            settings.ShowsCounts ? settings.CountFieldName : null,
            counts => sort(MillerValue.FromMap(counts), flags).MapValue,
            new TallyValueReader(surroundings));
    }

    private sealed class Settings
    {
        public IReadOnlyList<string>? FieldNames { get; set; }

        public long MaximumGroups { get; set; } = 10;

        public bool ShowsCounts { get; private set; } = true;

        public string CountFieldName { get; set; } = "count";

        public VerbParseResult? WithoutCounts()
        {
            this.ShowsCounts = false;
            return null;
        }
    }
}
