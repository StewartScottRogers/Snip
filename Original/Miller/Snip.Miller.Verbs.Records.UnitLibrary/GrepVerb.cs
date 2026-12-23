using System.Text.RegularExpressions;

namespace Snip.Miller.Verbs.Records;

/// <summary>mlr 6.24.0's <c>grep</c>: its flags, its usage and its catalogue entry (<c>pkg/transformers/grep.go</c>).</summary>
internal static class GrepVerb
{
    private const string Name = "grep";

    private const string Usage =
        "Usage: mlr grep [options] {regular expression}\n" +
        "Passes through records which match the regular expression.\n" +
        "Options:\n" +
        "-i        Use case-insensitive search.\n" +
        "-v        Invert: pass through records which do not match the regex.\n" +
        "-a        Only grep for values, not keys and values.\n" +
        "-h|--help Show this message.\n" +
        "Note that \"mlr filter\" is more powerful, but requires you to know field names.\n" +
        "By contrast, \"mlr grep\" allows you to regex-match the entire record. It does this\n" +
        "by formatting each record in memory as DKVP (or NIDX, if -a is supplied), using\n" +
        "OFS \",\" and OPS \"=\", and matching the resulting line against the regex specified\n" +
        "here. In particular, the regex is not applied to the input stream: if you have\n" +
        "CSV with header line \"x,y,z\" and data line \"1,2,3\" then the regex will be\n" +
        "matched, not against either of these lines, but against the DKVP line\n" +
        "\"x=1,y=2,z=3\".  Furthermore, not all the options to system grep are supported,\n" +
        "and this command is intended to be merely a keystroke-saver. To get all the\n" +
        "features of system grep, you can do\n" +
        "  \"mlr --odkvp ... | grep ... | mlr --idkvp ...\"\n";

    private static readonly Dictionary<string, VerbFlagHandler<Settings>> Flags = new(StringComparer.Ordinal)
    {
        ["-i"] = (settings, _, _) => Set(() => settings.IgnoresCase = true),
        ["-v"] = (settings, _, _) => Set(() => settings.Inverts = true),
        ["-a"] = (settings, _, _) => Set(() => settings.ValuesOnly = true),
    };

    /// <summary>Gets the verb's catalogue entry.</summary>
    public static VerbEntry Entry { get; } = new(Name, Usage, Parse);

    private static VerbParseResult Parse(IReadOnlyList<string> arguments, int verbIndex)
    {
        VerbArgumentCursor cursor = new(Name, arguments, verbIndex);
        Settings settings = new();
        return VerbFlagLoop.Run(cursor, settings, Flags, Usage) ?? ParsePattern(settings, cursor);
    }

    private static VerbParseResult ParsePattern(Settings settings, VerbArgumentCursor cursor)
    {
        if (cursor.AtEnd)
        {
            return cursor.Error("pattern required");
        }

        string pattern = settings.IgnoresCase ? "(?i)" + cursor.Current : cursor.Current;
        cursor.Advance();
        return GrepRegex.TryCompile(pattern, out Regex? regex, out string error)
            ? VerbParseResult.Parsed(cursor.Index, surroundings => new FilteringTransformer(TestOf(settings, regex, new RecordTexts(surroundings))))
            : cursor.Error($"invalid regex \"{pattern}\": {error}");
    }

    private static Func<MillerMap, bool> TestOf(Settings settings, Regex regex, RecordTexts texts)
    {
        Func<MillerMap, string> textOf = settings.ValuesOnly ? texts.Values : texts.NamesAndValues;
        return record => regex.IsMatch(textOf(record)) != settings.Inverts;
    }

    private static VerbParseResult? Set(Action set)
    {
        set();
        return null;
    }

    private sealed class Settings
    {
        public bool IgnoresCase { get; set; }

        public bool Inverts { get; set; }

        public bool ValuesOnly { get; set; }
    }
}
