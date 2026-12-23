namespace Snip.Miller.Verbs.Records;

/// <summary>mlr 6.24.0's <c>repeat</c>: its flags, its usage and its catalogue entry (<c>pkg/transformers/repeat.go</c>).</summary>
internal static class RepeatVerb
{
    private const string Name = "repeat";

    private const string Usage =
        "Usage: mlr repeat [options]\n" +
        "Copies input records to output records multiple times.\n" +
        "Options must be exactly one of -n or -f.\n" +
        "Options:\n" +
        "-n {repeat count} Repeat each input record this many times.\n" +
        "-f {field name}   Same as -n, but take the repeat count from the specified field\n" +
        "                  name of each input record.\n" +
        "-h|--help         Show this message.\n" +
        "Example:\n" +
        "  echo x=0 | mlr repeat -n 4 then put '$x=urand()'\n" +
        "produces:\n" +
        " x=0.488189\n" +
        " x=0.484973\n" +
        " x=0.704983\n" +
        " x=0.147311\n" +
        "Example:\n" +
        "  echo a=1,b=2,c=3 | mlr repeat -f b\n" +
        "produces:\n" +
        "  a=1,b=2,c=3\n" +
        "  a=1,b=2,c=3\n" +
        "Example:\n" +
        "  echo a=1,b=2,c=3 | mlr repeat -f c\n" +
        "produces:\n" +
        "  a=1,b=2,c=3\n" +
        "  a=1,b=2,c=3\n" +
        "  a=1,b=2,c=3\n";

    private static readonly Dictionary<string, VerbFlagHandler<Settings>> Flags = new(StringComparer.Ordinal)
    {
        ["-n"] = (settings, _, cursor) => cursor.TakeInt(count => settings.CountOf = _ => count),
        ["-f"] = (settings, flag, cursor) => cursor.TakeText(flag, name => settings.CountOf = record => IntIn(record.Get(name))),
    };

    /// <summary>Gets the verb's catalogue entry.</summary>
    public static VerbEntry Entry { get; } = new(Name, Usage, Parse);

    private static VerbParseResult Parse(IReadOnlyList<string> arguments, int verbIndex)
    {
        VerbArgumentCursor cursor = new(Name, arguments, verbIndex);
        Settings settings = new();
        return VerbFlagLoop.Run(cursor, settings, Flags, Usage) ?? Finish(settings.CountOf, cursor);
    }

    private static VerbParseResult Finish(Func<MillerMap, long>? countOf, VerbArgumentCursor cursor) =>
        countOf is null
            ? cursor.Error("-n or -f is required")
            : VerbParseResult.Parsed(cursor.Index, _ => new RepeatTransformer(countOf));

    /// <summary>Gives the field's int; a field that is missing or holds anything else, <c>2.0</c> included, asks for no copy.</summary>
    private static long IntIn(MillerValue value) => value.Kind == MillerValueKind.Int ? value.IntValue : 0;

    private sealed class Settings
    {
        /// <summary>Gets or sets where the count comes from: the last of <c>-n</c> and <c>-f</c>, or <see langword="null"/> with neither.</summary>
        public Func<MillerMap, long>? CountOf { get; set; }
    }
}
