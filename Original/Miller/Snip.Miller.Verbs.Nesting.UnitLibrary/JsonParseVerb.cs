using Snip.Miller.Formats.Json;

namespace Snip.Miller.Verbs.Nesting;

/// <summary>mlr 6.24.0's <c>json-parse</c>: its flags, its usage and its catalogue entry (<c>pkg/transformers/json_parse.go</c>).</summary>
internal static class JsonParseVerb
{
    private const string Name = "json-parse";

    private const string Usage =
        "Usage: mlr json-parse [options]\n" +
        "Tries to convert string field values to parsed JSON, e.g. \"[1,2,3]\" -> [1,2,3].\n" +
        "Options:\n" +
        "-f {a,b,c} Comma-separated list of field names to json-parse (default all).\n" +
        "-k         If supplied, then on parse fail for any cell, keep the (unparsable)\n" +
        "           input value for the cell.\n" +
        "-h|--help  Show this message.\n";

    private static readonly Dictionary<string, VerbFlagHandler<Settings>> Flags = new(StringComparer.Ordinal)
    {
        ["-f"] = (settings, flag, cursor) => cursor.TakeNames(flag, names => settings.FieldNames = names.ToHashSet(StringComparer.Ordinal)),
        ["-k"] = (settings, _, _) =>
        {
            settings.KeepsWhatIsNotJson = true;
            return null;
        },
    };

    /// <summary>Gets the verb's catalogue entry.</summary>
    public static VerbEntry Entry { get; } = new(Name, Usage, Parse);

    private static VerbParseResult Parse(IReadOnlyList<string> arguments, int verbIndex)
    {
        VerbArgumentCursor cursor = new(Name, arguments, verbIndex);
        Settings settings = new();
        return VerbFlagLoop.Run(cursor, settings, Flags, Usage)
            ?? VerbParseResult.Parsed(cursor.Index, surroundings => RecordMappingTransformer.OfValues(
                settings.FieldNames,
                value => JsonText.Parse(TextOf(value), surroundings.InferType) ?? (settings.KeepsWhatIsNotJson ? value : MillerValue.Error)));
    }

    /// <summary>Gives the text mlr parses: a value that is already a map or an array is written as JSON and read again.</summary>
    private static string TextOf(MillerValue value) =>
        value.Kind is MillerValueKind.Map or MillerValueKind.Array ? JsonText.Write(value, multiLine: false) : value.OutputText;

    private sealed class Settings
    {
        public IReadOnlySet<string>? FieldNames { get; set; }

        public bool KeepsWhatIsNotJson { get; set; }
    }
}
