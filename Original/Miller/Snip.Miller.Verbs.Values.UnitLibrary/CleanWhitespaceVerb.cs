namespace Snip.Miller.Verbs.Values;

/// <summary>mlr 6.24.0's <c>clean-whitespace</c>: its flags, its usage and its catalogue entry (<c>pkg/transformers/clean_whitespace.go</c>).</summary>
internal static class CleanWhitespaceVerb
{
    private const string Name = "clean-whitespace";

    private const string Usage =
        "Usage: mlr clean-whitespace [options]\n" +
        "For each record, for each field in the record, whitespace-cleans the keys and/or\n" +
        "values. Whitespace-cleaning entails stripping leading and trailing whitespace,\n" +
        "and replacing multiple whitespace with singles. For finer-grained control,\n" +
        "please see the DSL functions lstrip, rstrip, strip, collapse_whitespace,\n" +
        "and clean_whitespace.\n" +
        "\n" +
        "Options:\n" +
        "-k|--keys-only   Do not touch values.\n" +
        "-v|--values-only Do not touch keys.\n" +
        "-h|--help        Show this message.\n" +
        "It is an error to specify -k as well as -v -- to clean keys and values,\n" +
        "leave off -k as well as -v.\n";

    // Despite the usage, mlr accepts both flags and the last one wins.
    private static readonly Dictionary<string, VerbFlagHandler<Settings>> Flags = new(StringComparer.Ordinal)
    {
        ["-k"] = CleanKeysOnly,
        ["--keys-only"] = CleanKeysOnly,
        ["-v"] = CleanValuesOnly,
        ["--values-only"] = CleanValuesOnly,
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

    private static IRecordTransformer Construct(Settings settings, VerbSurroundings surroundings)
    {
        VerbBuiltInFunction clean = surroundings.FindFunction("clean_whitespace", 1);
        Func<MillerValue, MillerValue> changeValue = settings.CleansValues ? value => clean(value) : value => value;
        return settings.CleansKeys
            ? new FieldNameTransformer(name => clean(MillerValue.FromString(name)).OutputText, changeValue)
            : new FieldValueTransformer(_ => true, changeValue);
    }

    private static VerbParseResult? CleanKeysOnly(Settings settings, string flag, VerbArgumentCursor cursor) => settings.Choose(keys: true, values: false);

    private static VerbParseResult? CleanValuesOnly(Settings settings, string flag, VerbArgumentCursor cursor) => settings.Choose(keys: false, values: true);

    private sealed class Settings
    {
        public bool CleansKeys { get; private set; } = true;

        public bool CleansValues { get; private set; } = true;

        public VerbParseResult? Choose(bool keys, bool values)
        {
            this.CleansKeys = keys;
            this.CleansValues = values;
            return null;
        }
    }
}
