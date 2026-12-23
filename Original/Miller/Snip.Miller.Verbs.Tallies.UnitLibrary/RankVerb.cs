namespace Snip.Miller.Verbs.Tallies;

/// <summary>mlr 6.24.0's <c>rank</c>: its flags, its usage and its catalogue entry (<c>pkg/transformers/rank.go</c>).</summary>
internal static class RankVerb
{
    private const string Name = "rank";

    private const string Usage =
        "Usage: mlr rank [options]\n" +
        "For each record's value in specified fields, computes the standard\n" +
        "competition rank (1,2,2,4,...) of that value among all input records,\n" +
        "optionally within groups.\n" +
        "E.g. with input records x=10, x=20, x=20, and x=30, emits output records\n" +
        "x=10,x_rank=1  x=20,x_rank=2  x=20,x_rank=2  and  x=30,x_rank=4.\n" +
        "\n" +
        "Note: by default this is a two-pass algorithm: on the first pass it retains\n" +
        "input records and their values; on the second pass it computes ranks and\n" +
        "emits output records, in original input order. This means it produces no\n" +
        "output until all input is read, but gives correct ranks regardless of input\n" +
        "order. Use --sorted for a single-pass streaming alternative.\n" +
        "\n" +
        "Options:\n" +
        "-f {a,b,c} Field name(s) to rank.\n" +
        "-g {d,e,f} Optional group-by-field name(s).\n" +
        "--sorted   Promise that the input is already sorted by the field(s) being ranked\n" +
        "           (within each group, if -g is given). This computes rank in a single\n" +
        "           streaming pass and O(1) space, by comparing each record's value only\n" +
        "           to the immediately preceding one, rather than buffering all records\n" +
        "           to compute an order-independent rank. Produces wrong output if the\n" +
        "           input is not in fact sorted.\n" +
        "-h|--help  Show this message.\n" +
        "Example: mlr rank -f x data/rank-example.csv\n" +
        "Example: mlr rank -f x -g g data/rank-example.csv\n" +
        "Example: mlr sort -f x then rank -f x --sorted data/rank-example.csv\n";

    private static readonly Dictionary<string, VerbFlagHandler<Settings>> Flags = new(StringComparer.Ordinal)
    {
        ["-f"] = (settings, flag, cursor) => cursor.TakeNames(flag, names => settings.FieldNames = names),
        ["-g"] = (settings, flag, cursor) => cursor.TakeNames(flag, names => settings.GroupByFieldNames = names),
        ["--sorted"] = (settings, _, _) => settings.WithSortedInput(),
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
        TallyValueReader reader = new(surroundings);
        return settings.InputIsSorted
            ? new SortedRankTransformer(fieldNames, settings.GroupByFieldNames, reader)
            : new RankTransformer(fieldNames, settings.GroupByFieldNames, new CollatingOrder(surroundings), reader);
    }

    private sealed class Settings
    {
        public IReadOnlyList<string>? FieldNames { get; set; }

        public IReadOnlyList<string> GroupByFieldNames { get; set; } = [];

        public bool InputIsSorted { get; private set; }

        public VerbParseResult? WithSortedInput()
        {
            this.InputIsSorted = true;
            return null;
        }
    }
}
