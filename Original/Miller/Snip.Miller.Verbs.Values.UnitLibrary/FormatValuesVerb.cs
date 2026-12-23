namespace Snip.Miller.Verbs.Values;

/// <summary>mlr 6.24.0's <c>format-values</c>: its flags, its usage and its catalogue entry (<c>pkg/transformers/format_values.go</c>).</summary>
internal static class FormatValuesVerb
{
    private const string Name = "format-values";

    private const string Usage =
        "Usage: mlr format-values [options]\n" +
        "Applies format strings to all field values, depending on autodetected type.\n" +
        "* If a field value is detected to be integer, applies integer format.\n" +
        "* Else, if a field value is detected to be float, applies float format.\n" +
        "* Else, applies string format.\n" +
        "\n" +
        "Note: this is a low-keystroke way to apply formatting to many fields. To get\n" +
        "finer control, please see the fmtnum function within the mlr put DSL.\n" +
        "\n" +
        "Note: this verb lets you apply arbitrary format strings, which can produce\n" +
        "undefined behavior and/or program crashes.  See your system's \"man printf\".\n" +
        "\n" +
        "Options:\n" +
        "-i {integer format} Integer format string; defaults to \"%d\". Examples: \"%06lld\",\n" +
        "                    \"%08llx\". Note that Miller integers are long long so you\n" +
        "                    must use formats which apply to long long, e.g. with ll in\n" +
        "                    them. Undefined behavior results otherwise.\n" +
        "-f {float format}   Float format string; defaults to \"%f\". Examples: \"%8.3lf\",\n" +
        "                    \"%.6le\". Note that Miller floats are double-precision so you\n" +
        "                    must use formats which apply to double, e.g. with l[efg] in\n" +
        "                    them. Undefined behavior results otherwise.\n" +
        "-s {string format}  String format string; defaults to \"%s\". Examples: \"_%s\",\n" +
        "                    \"%08s\". Note that you must use formats which apply to\n" +
        "                    string, e.g. with s in them. Undefined behavior results\n" +
        "                    otherwise.\n" +
        "-n                  Coerce field values autodetected as int to float, and then\n" +
        "                    apply the float format.\n" +
        "-h|--help           Show this message.\n";

    private static readonly Dictionary<string, VerbFlagHandler<Settings>> Flags = new(StringComparer.Ordinal)
    {
        ["-i"] = (settings, flag, cursor) => cursor.TakeText(flag, value => settings.IntegerFormat = value),
        ["-f"] = (settings, flag, cursor) => cursor.TakeText(flag, value => settings.FloatFormat = value),
        ["-s"] = (settings, flag, cursor) => cursor.TakeText(flag, value => settings.StringFormat = value),
        ["-n"] = (settings, _, _) =>
        {
            settings.IntegersTakeFloatFormat = true;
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
            ?? VerbParseResult.Parsed(cursor.Index, surroundings => Construct(settings, surroundings));
    }

    private static FieldValueTransformer Construct(Settings settings, VerbSurroundings surroundings)
    {
        // In mlr's order: the first format it cannot use is the one it names.
        VerbBuiltInFunction formatNumber = surroundings.FindFunction("fmtnum", 2);
        ValueFormat ofStrings = ValueFormat.Create(settings.StringFormat, formatNumber);
        ValueFormat ofIntegers = ValueFormat.Create(settings.IntegerFormat, formatNumber);
        ValueFormat ofFloats = ValueFormat.Create(settings.FloatFormat, formatNumber);
        ofIntegers = settings.IntegersTakeFloatFormat ? ofFloats : ofIntegers;
        return new FieldValueTransformer(_ => true, value => value.Kind switch
        {
            MillerValueKind.Int => ofIntegers.Format(value),
            MillerValueKind.Float => ofFloats.Format(value),
            MillerValueKind.String or MillerValueKind.Empty => ofStrings.Format(value),
            _ => value,
        });
    }

    private sealed class Settings
    {
        public string IntegerFormat { get; set; } = "%d";

        public string FloatFormat { get; set; } = "%f";

        public string StringFormat { get; set; } = "%s";

        public bool IntegersTakeFloatFormat { get; set; }
    }
}
