namespace Snip.Miller.Verbs.Charts;

/// <summary>mlr 6.24.0's <c>sparkline</c>: its flags, its usage and its catalogue entry (<c>pkg/transformers/sparkline.go</c>).</summary>
internal static class SparklineVerb
{
    private const string Name = "sparkline";

    private const string Usage =
        "Usage: mlr sparkline [options]\n" +
        "Reduces numeric field(s), across all records in input order, to a compact\n" +
        "Unicode sparkline -- one block character per record -- for visualizing\n" +
        "trends. Emits one output record per field. Holds all records in memory\n" +
        "before producing any output.\n" +
        "Options:\n" +
        "-f {a,b,c} Field names to sparkline.\n" +
        "-h|--help  Show this message.\n";

    private static readonly Dictionary<string, VerbFlagHandler<Settings>> Flags = new(StringComparer.Ordinal)
    {
        ["-f"] = (settings, flag, cursor) => cursor.TakeNames(flag, names => settings.FieldNames = names),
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
            ? VerbParseResult.Parsed(cursor.Index, surroundings => new SparklineTransformer(fieldNames, surroundings.FindFunction("sparkline", 1)))
            : cursor.Error("-f field names required");
    }

    private sealed class Settings
    {
        public IReadOnlyList<string>? FieldNames { get; set; }
    }
}
