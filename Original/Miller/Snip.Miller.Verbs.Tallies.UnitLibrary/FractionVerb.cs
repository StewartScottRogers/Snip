namespace Snip.Miller.Verbs.Tallies;

/// <summary>mlr 6.24.0's <c>fraction</c>: its flags, its usage and its catalogue entry (<c>pkg/transformers/fraction.go</c>).</summary>
internal static class FractionVerb
{
    private const string Name = "fraction";

    private const string Usage =
        "Usage: mlr fraction [options]\n" +
        "For each record's value in specified fields, computes the ratio of that\n" +
        "value to the sum of values in that field over all input records.\n" +
        "E.g. with input records  x=1  x=2  x=3  and  x=4, emits output records\n" +
        "x=1,x_fraction=0.1  x=2,x_fraction=0.2  x=3,x_fraction=0.3  and  x=4,x_fraction=0.4\n" +
        "\n" +
        "Note: this is internally a two-pass algorithm: on the first pass it retains\n" +
        "input records and accumulates sums; on the second pass it computes quotients\n" +
        "and emits output records. This means it produces no output until all input is read.\n" +
        "\n" +
        "Options:\n" +
        "-f {a,b,c} Field name(s) for fraction calculation\n" +
        "-g {d,e,f} Optional group-by-field name(s) for fraction counts\n" +
        "-p         Produce percents [0..100], not fractions [0..1]. Output field names\n" +
        "           end with \"_percent\" rather than \"_fraction\"\n" +
        "-c         Produce cumulative distributions, i.e. running sums: each output\n" +
        "           value folds in the sum of the previous for the specified group. E.g.\n" +
        "           with input records x=1 x=2 x=3 and x=4, emits output records\n" +
        "           x=1,x_cumulative_fraction=0.1 x=2,x_cumulative_fraction=0.3\n" +
        "           x=3,x_cumulative_fraction=0.6 and x=4,x_cumulative_fraction=1.0\n" +
        "-h|--help  Show this message.\n";

    private static readonly Dictionary<string, VerbFlagHandler<Settings>> Flags = new(StringComparer.Ordinal)
    {
        ["-f"] = (settings, flag, cursor) => cursor.TakeNames(flag, names => settings.FieldNames = names),
        ["-g"] = (settings, flag, cursor) => cursor.TakeNames(flag, names => settings.GroupByFieldNames = names),
        ["-p"] = (settings, _, _) => settings.WithPercents(),
        ["-c"] = (settings, _, _) => settings.WithRunningSums(),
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

    private static FractionTransformer Construct(IReadOnlyList<string> fieldNames, Settings settings, VerbSurroundings surroundings) => new(
        fieldNames,
        settings.GroupByFieldNames,
        (settings.IsCumulative ? "_cumulative" : string.Empty) + (settings.GivesPercents ? "_percent" : "_fraction"),
        settings.IsCumulative,
        new FractionArithmetic(surroundings, settings.GivesPercents ? 100 : 1),
        new TallyValueReader(surroundings));

    private sealed class Settings
    {
        public IReadOnlyList<string>? FieldNames { get; set; }

        public IReadOnlyList<string> GroupByFieldNames { get; set; } = [];

        public bool GivesPercents { get; private set; }

        public bool IsCumulative { get; private set; }

        public VerbParseResult? WithPercents()
        {
            this.GivesPercents = true;
            return null;
        }

        public VerbParseResult? WithRunningSums()
        {
            this.IsCumulative = true;
            return null;
        }
    }
}
