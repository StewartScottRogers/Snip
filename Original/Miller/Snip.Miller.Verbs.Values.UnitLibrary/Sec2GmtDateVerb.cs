namespace Snip.Miller.Verbs.Values;

/// <summary>mlr 6.24.0's <c>sec2gmtdate</c>: its usage and its catalogue entry (<c>pkg/transformers/sec2gmtdate.go</c>).</summary>
internal static class Sec2GmtDateVerb
{
    private const string Name = "sec2gmtdate";

    private const string Usage =
        "Usage: mlr sec2gmtdate {comma-separated list of field names}\n" +
        "Replaces a numeric field representing seconds since the epoch with the\n" +
        "corresponding GMT year-month-day timestamp; leaves non-numbers as-is.\n" +
        "This is nothing more than a keystroke-saver for the sec2gmtdate function:\n" +
        "  mlr sec2gmtdate time1,time2\n" +
        "is the same as\n" +
        "  mlr put '$time1=sec2gmtdate($time1);$time2=sec2gmtdate($time2)'\n" +
        "Options:\n" +
        "-h|--help Show this message.\n";

    private static readonly Dictionary<string, VerbFlagHandler<bool>> NoFlags = [];

    /// <summary>Gets the verb's catalogue entry.</summary>
    public static VerbEntry Entry { get; } = new(Name, Usage, Parse);

    private static VerbParseResult Parse(IReadOnlyList<string> arguments, int verbIndex)
    {
        VerbArgumentCursor cursor = new(Name, arguments, verbIndex);
        VerbParseResult? stop = VerbFlagLoop.Run(cursor, false, NoFlags, Usage);
        if (stop is not null)
        {
            return stop;
        }

        if (cursor.AtEnd)
        {
            return cursor.Error("field names required");
        }

        string fieldNames = cursor.Current;
        cursor.Advance();

        // mlr looks at the first byte of the argument without checking that there is one.
        return fieldNames.Length == 0
            ? VerbParseResult.ReadPastTheEnd(0)
            : VerbParseResult.Parsed(cursor.Index, surroundings => Construct(fieldNames, surroundings));
    }

    private static FieldValueTransformer Construct(string fieldNames, VerbSurroundings surroundings)
    {
        VerbBuiltInFunction toDate = surroundings.FindFunction("sec2gmtdate", 1);
        HashSet<string> names = VerbArgumentCursor.SplitNames(fieldNames).ToHashSet(StringComparer.Ordinal);
        return new FieldValueTransformer(names.Contains, value => toDate(value));
    }
}
