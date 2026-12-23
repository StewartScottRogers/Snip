namespace Snip.Miller.Verbs.Summaries;

/// <summary>mlr 6.24.0's <c>describe</c>: its flags, its usage and its catalogue entry (<c>pkg/transformers/describe.go</c>).</summary>
internal static class DescribeVerb
{
    private const string Name = "describe";

    private const string Usage =
        "Usage: mlr describe [options]\n" +
        "Shows a compact schema for the input data: field names, types, and value shape.\n" +
        "Emits one output record per input field, with types seen, counts, cardinality,\n" +
        "min/max, and (for low-cardinality fields) the complete set of distinct values.\n" +
        "\n" +
        "Output fields, one record per input field:\n" +
        "  field_name      name of the input field\n" +
        "  types           map from type name (int, string, etc.) to occurrence count\n" +
        "  count           number of records in which the field appears\n" +
        "  null_count      count of field values either empty string or JSON null\n" +
        "  distinct_count  count of distinct values for the field\n" +
        "  min, max        minimum/maximum field value (works for strings as well as numbers)\n" +
        "  values          all distinct values, in order first seen -- only for fields\n" +
        "                  whose distinct_count is within the -n limit\n" +
        "\n" +
        "Notes:\n" +
        "* Distinctness is computed on string representations -- so 4.1 and 4.10 are counted as distinct here.\n" +
        "* Use `mlr --ojson describe` for a machine-readable JSON document; in tabular\n" +
        "  output formats the types map and values array are flattened.\n" +
        "* See also the summary verb, which reports summary statistics (mean, percentiles, etc.).\n" +
        "\n" +
        "Options:\n" +
        "-n|--max-values {n} List a field's distinct values only if it has at most {n} of\n" +
        "                    them; 0 suppresses the values array entirely. Defaults to\n" +
        "                    20.\n" +
        "-h|--help           Show this message.\n";

    private static readonly Dictionary<string, VerbFlagHandler<Settings>> Flags = new(StringComparer.Ordinal)
    {
        ["-n"] = TakeMaximumValues,
        ["--max-values"] = TakeMaximumValues,
    };

    /// <summary>Gets the verb's catalogue entry.</summary>
    public static VerbEntry Entry { get; } = new(Name, Usage, Parse);

    private static VerbParseResult Parse(IReadOnlyList<string> arguments, int verbIndex)
    {
        VerbArgumentCursor cursor = new(Name, arguments, verbIndex);
        Settings settings = new();
        return VerbFlagLoop.Run(cursor, settings, Flags, Usage)
            ?? VerbParseResult.Parsed(cursor.Index, surroundings => Construct(settings, surroundings));
    }

    private static DescribeTransformer Construct(Settings settings, VerbSurroundings surroundings)
    {
        VerbBuiltInFunction toJson = surroundings.FindFunction("json_stringify", 2);
        return new DescribeTransformer(settings.MaximumValues, collection => toJson(collection, MillerValue.True).OutputText);
    }

    private static VerbParseResult? TakeMaximumValues(Settings settings, string flag, VerbArgumentCursor cursor) =>
        cursor.TakeInt(value => settings.MaximumValues = value)
        ?? (settings.MaximumValues < 0 ? cursor.Error($"option \"{flag}\" requires a non-negative value") : null);

    private sealed class Settings
    {
        public long MaximumValues { get; set; } = 20;
    }
}
