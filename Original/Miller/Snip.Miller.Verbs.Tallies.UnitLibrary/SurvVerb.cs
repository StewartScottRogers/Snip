namespace Snip.Miller.Verbs.Tallies;

/// <summary>mlr 6.24.0's <c>surv</c>: its flags, its usage and its catalogue entry (<c>pkg/transformers/surv.go</c>).</summary>
internal static class SurvVerb
{
    private const string Name = "surv";

    private const string Usage =
        "Usage: mlr surv -d {duration-field} -s {status-field}\n" +
        "\n" +
        "Estimate Kaplan-Meier survival curve (right-censored).\n" +
        "Options:\n" +
        "-d {field} Name of duration field (time-to-event or censoring).\n" +
        "-s {field} Name of status field (0=censored, 1=event).\n" +
        "-h|--help  Show this message.\n";

    /// <summary>Gets the verb's catalogue entry.</summary>
    public static VerbEntry Entry { get; } = new(Name, Usage, Parse);

    private static VerbParseResult Parse(IReadOnlyList<string> arguments, int verbIndex)
    {
        VerbArgumentCursor cursor = new(Name, arguments, verbIndex);
        Dictionary<string, string> fieldNames = new(StringComparer.Ordinal) { ["-d"] = string.Empty, ["-s"] = string.Empty };
        return ReadFlags(cursor, fieldNames) ?? VerbParseResult.Parsed(
            cursor.Index,
            surroundings => new SurvTransformer(Required("-d", fieldNames), Required("-s", fieldNames), new TallyValueReader(surroundings)));
    }

    /// <summary>Reads the flags. Unlike other verbs, this one leaves a flag it does not know to mlr's main flags, and notices a missing flag only when it is constructed.</summary>
    private static VerbParseResult? ReadFlags(VerbArgumentCursor cursor, Dictionary<string, string> fieldNames)
    {
        while (cursor.AtFlag)
        {
            string flag = cursor.Current;
            if (AsksForHelp(flag))
            {
                return VerbParseResult.Help(Usage);
            }

            if (!fieldNames.ContainsKey(flag))
            {
                return null;
            }

            VerbParseResult? stop = TakeFieldName(flag, cursor, fieldNames);
            if (stop is not null)
            {
                return stop;
            }
        }

        return null;
    }

    private static bool AsksForHelp(string flag) => flag is "-h" or "--help";

    private static VerbParseResult? TakeFieldName(string flag, VerbArgumentCursor cursor, Dictionary<string, string> fieldNames)
    {
        cursor.Advance();
        if (cursor.AtEnd)
        {
            return cursor.Error($"{flag} requires an argument");
        }

        fieldNames[flag] = cursor.Current;
        cursor.Advance();
        return null;
    }

    private static string Required(string flag, Dictionary<string, string> fieldNames) =>
        fieldNames[flag].Length > 0 ? fieldNames[flag] : throw new VerbStoppedException($"mlr surv: {flag} option is required\n");
}
