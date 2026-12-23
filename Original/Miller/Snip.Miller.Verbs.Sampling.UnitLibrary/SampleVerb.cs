namespace Snip.Miller.Verbs.Sampling;

/// <summary>mlr 6.24.0's <c>sample</c>: its flags, its usage and its catalogue entry (<c>pkg/transformers/sample.go</c>).</summary>
internal static class SampleVerb
{
    private const string Name = "sample";

    private const string Usage =
        "Usage: mlr sample [options]\n" +
        "Reservoir sampling (subsampling without replacement), optionally by category.\n" +
        "See also mlr bootstrap and mlr shuffle.\n" +
        "Options:\n" +
        "-g {a,b,c} Optional: group-by-field names for samples, e.g. a,b,c.\n" +
        "-k {k}     Required: number of records to output in total, or by group if using\n" +
        "           -g.\n" +
        "-h|--help  Show this message.\n";

    private static readonly Dictionary<string, VerbFlagHandler<Settings>> Flags = new(StringComparer.Ordinal)
    {
        ["-g"] = (settings, flag, cursor) => cursor.TakeNames(flag, names => settings.GroupByFieldNames = names),
        ["-k"] = (settings, _, cursor) => cursor.TakeInt(value => settings.SampleCount = value),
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

        return settings.SampleCount < 0
            ? cursor.Error("sample count must be non-negative")
            : VerbParseResult.Parsed(cursor.Index, surroundings => Construct(settings, surroundings));
    }

    private static SampleTransformer Construct(Settings settings, VerbSurroundings surroundings) =>
        new(settings.SampleCount, new GroupingKey(settings.GroupByFieldNames, surroundings.FindFunction("json_stringify", 2)), surroundings.RandomDraws);

    private sealed class Settings
    {
        public IReadOnlyList<string> GroupByFieldNames { get; set; } = [];

        public long SampleCount { get; set; } = -1;
    }
}
