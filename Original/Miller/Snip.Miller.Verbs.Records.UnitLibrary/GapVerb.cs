namespace Snip.Miller.Verbs.Records;

/// <summary>mlr 6.24.0's <c>gap</c>: its flags, its usage and its catalogue entry (<c>pkg/transformers/gap.go</c>).</summary>
internal static class GapVerb
{
    private const string Name = "gap";

    // mlr's own mark for no -n, so that -n -1 counts as none.
    private const long NoCount = -1;

    private const string Usage =
        "Usage: mlr gap [options]\n" +
        "Emits an empty record every n records, or when certain values change.\n" +
        "One of -n or -g is required.\n" +
        "Options:\n" +
        "-g {a,b,c} Print a gap whenever values of these fields (e.g. a,b,c) changes.\n" +
        "-n {n}     Print a gap every n records. Ignored if -g is present.\n" +
        "-h|--help  Show this message.\n";

    private static readonly Dictionary<string, VerbFlagHandler<Settings>> Flags = new(StringComparer.Ordinal)
    {
        ["-g"] = (settings, flag, cursor) => cursor.TakeNames(flag, names => settings.GroupByFieldNames = names),
        ["-n"] = (settings, _, cursor) => cursor.TakeInt(count => settings.Count = count),
    };

    /// <summary>Gets the verb's catalogue entry.</summary>
    public static VerbEntry Entry { get; } = new(Name, Usage, Parse);

    private static VerbParseResult Parse(IReadOnlyList<string> arguments, int verbIndex)
    {
        VerbArgumentCursor cursor = new(Name, arguments, verbIndex);
        Settings settings = new();
        return VerbFlagLoop.Run(cursor, settings, Flags, Usage) ?? Finish(settings, cursor);
    }

    private static VerbParseResult Finish(Settings settings, VerbArgumentCursor cursor)
    {
        if (settings.GroupByFieldNames is IReadOnlyList<string> fieldNames)
        {
            return VerbParseResult.Parsed(cursor.Index, surroundings => new GapTransformer(ChangeOf(fieldNames, new RecordTexts(surroundings))));
        }

        return settings.Count == NoCount
            ? VerbParseResult.Failed(Usage.TrimEnd('\n'))
            : VerbParseResult.Parsed(cursor.Index, _ => new GapTransformer((_, countBefore) => IsMultiple(countBefore, settings.Count)));
    }

    /// <summary>Tells whether the fields' values differ from the record before; a record that lacks one counts as having the empty value.</summary>
    private static Func<MillerMap, long, bool> ChangeOf(IReadOnlyList<string> fieldNames, RecordTexts texts)
    {
        string previous = string.Empty;
        return (record, _) =>
        {
            string current = texts.JoinSelected(record, fieldNames) ?? string.Empty;
            bool changed = current != previous;
            previous = current;
            return changed;
        };
    }

    /// <summary>Tells whether a batch ends; with <c>-n 0</c> mlr panics at the second record, exit 2, where this ends the run with exit 1, all a verb can ask for.</summary>
    private static bool IsMultiple(long countBefore, long batchSize)
    {
        if (countBefore == 0)
        {
            return false;
        }

        return batchSize == 0
            ? throw new VerbStoppedException("panic: runtime error: integer divide by zero\n")
            : countBefore % batchSize == 0;
    }

    private sealed class Settings
    {
        public long Count { get; set; } = NoCount;

        /// <summary>Gets or sets the names <c>-g</c> gave, or <see langword="null"/> without it; <c>-g ''</c> gives none and is not the same.</summary>
        public IReadOnlyList<string>? GroupByFieldNames { get; set; }
    }
}
