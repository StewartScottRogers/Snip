using Snip.Miller.Formats.Json;

namespace Snip.Miller.Verbs.Nesting;

/// <summary>mlr 6.24.0's <c>json-stringify</c>: its flags, its usage and its catalogue entry (<c>pkg/transformers/json_stringify.go</c>).</summary>
internal static class JsonStringifyVerb
{
    private const string Name = "json-stringify";

    private const string Usage =
        "Usage: mlr json-stringify [options]\n" +
        "Produces string field values from field-value data, e.g. [1,2,3] -> \"[1,2,3]\".\n" +
        "Options:\n" +
        "-f {a,b,c}   Comma-separated list of field names to json-stringify (default\n" +
        "             all).\n" +
        "--jvstack    Produce multi-line JSON output.\n" +
        "--no-jvstack Produce single-line JSON output per record (default).\n" +
        "-h|--help    Show this message.\n";

    private static readonly Dictionary<string, VerbFlagHandler<Settings>> Flags = new(StringComparer.Ordinal)
    {
        ["-f"] = (settings, flag, cursor) => cursor.TakeNames(flag, names => settings.FieldNames = names.ToHashSet(StringComparer.Ordinal)),
        ["--jvstack"] = (settings, _, _) => SetMultiLine(settings, true),
        ["--no-jvstack"] = (settings, _, _) => SetMultiLine(settings, false),
    };

    /// <summary>Gets the verb's catalogue entry.</summary>
    public static VerbEntry Entry { get; } = new(Name, Usage, Parse);

    private static VerbParseResult Parse(IReadOnlyList<string> arguments, int verbIndex)
    {
        VerbArgumentCursor cursor = new(Name, arguments, verbIndex);
        Settings settings = new();
        return VerbFlagLoop.Run(cursor, settings, Flags, Usage)
            ?? VerbParseResult.Parsed(cursor.Index, _ => RecordMappingTransformer.OfValues(
                settings.FieldNames,
                value => MillerAbsentValues.IsIn(value) ? MillerValue.Error : MillerValue.FromString(TextOf(value, settings.MultiLine))));
    }

    // Stacked, a deep value's text grows with the square of its depth, so its length is counted before it is made.
    private static string TextOf(MillerValue value, bool multiLine)
    {
        if (multiLine)
        {
            MillerValueString.ThrowIfTooLong(value);
        }

        return JsonText.Write(value, multiLine);
    }

    private static VerbParseResult? SetMultiLine(Settings settings, bool multiLine)
    {
        settings.MultiLine = multiLine;
        return null;
    }

    private sealed class Settings
    {
        public IReadOnlySet<string>? FieldNames { get; set; }

        public bool MultiLine { get; set; }
    }
}
