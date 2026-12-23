namespace Snip.Miller.Verbs.Tallies;

/// <summary>mlr 6.24.0's <c>count-similar</c>: its flags, its usage and its catalogue entry (<c>pkg/transformers/count_similar.go</c>).</summary>
internal static class CountSimilarVerb
{
    private const string Name = "count-similar";

    private const string Usage =
        "Usage: mlr count-similar [options]\n" +
        "Ingests all records, then emits each record augmented by a count of\n" +
        "the number of other records having the same group-by field values.\n" +
        "Options:\n" +
        "-g {a,b,c} Group-by-field names for counts, e.g. a,b,c\n" +
        "-o {name}  Field name for output-counts. Defaults to \"count\".\n" +
        "-h|--help  Show this message.\n";

    private static readonly Dictionary<string, VerbFlagHandler<Settings>> Flags = new(StringComparer.Ordinal)
    {
        ["-g"] = (settings, flag, cursor) => cursor.TakeNames(flag, names => settings.GroupByFieldNames = names),
        ["-o"] = (settings, flag, cursor) => cursor.TakeText(flag, name => settings.CountFieldName = name),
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

        return settings.GroupByFieldNames is { } groupByFieldNames
            ? VerbParseResult.Parsed(cursor.Index, surroundings => new CountSimilarTransformer(groupByFieldNames, settings.CountFieldName, new TallyValueReader(surroundings)))
            : cursor.Error("-g field names required");
    }

    private sealed class Settings
    {
        public IReadOnlyList<string>? GroupByFieldNames { get; set; }

        public string CountFieldName { get; set; } = "count";
    }
}
