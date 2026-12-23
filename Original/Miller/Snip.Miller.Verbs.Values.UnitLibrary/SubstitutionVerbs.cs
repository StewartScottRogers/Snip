namespace Snip.Miller.Verbs.Values;

/// <summary>
/// mlr 6.24.0's <c>sub</c>, <c>gsub</c> and <c>ssub</c> (<c>pkg/transformers/subs.go</c>): the DSL functions of those names
/// applied to the string values of the fields <c>-f</c>, <c>-r</c> or <c>-a</c> chooses. Any other value stays as it is.
/// </summary>
internal static class SubstitutionVerbs
{
    private const string Options =
        "Options:\n" +
        "-f {a,b,c} Field names to apply substitution to.\n" +
        "-r {regex} Regular expression for field names to apply substitution to.\n" +
        "-a         Apply substitution to all fields.\n" +
        "-h|--help  Show this message.\n";

    private const string SubUsage =
        "Usage: mlr sub [options]\n" +
        "Replaces old string with new string in specified field(s), with regex support\n" +
        "for the old string and not handling multiple matches, like the `sub` DSL function.\n" +
        "The replacement string supports C-style backslash escapes such as \\n, \\t,\n" +
        "and \\x1f. Write \\\\ to get a literal backslash.\n" +
        "See also the `gsub` and `ssub` verbs.\n" +
        Options;

    private const string GsubUsage =
        "Usage: mlr gsub [options]\n" +
        "Replaces old string with new string in specified field(s), with regex support\n" +
        "for the old string and handling multiple matches, like the `gsub` DSL function.\n" +
        "The replacement string supports C-style backslash escapes such as \\n, \\t,\n" +
        "and \\x1f. Write \\\\ to get a literal backslash.\n" +
        "See also the `sub` and `ssub` verbs.\n" +
        Options;

    private const string SsubUsage =
        "Usage: mlr ssub [options]\n" +
        "Replaces old string with new string in specified field(s), without regex support for\n" +
        "the old string, like the `ssub` DSL function.\n" +
        "Both the search and replacement strings support C-style backslash escapes such\n" +
        "as \\n, \\t, and \\x1f. Write \\\\ to get a literal backslash.\n" +
        "See also the `gsub` and `sub` verbs.\n" +
        Options;

    // What the flags leave behind depends on their order, as in mlr: -a forgets -r and -f before it, and -f forgets -a.
    private static readonly Dictionary<string, VerbFlagHandler<Settings>> Flags = new(StringComparer.Ordinal)
    {
        ["-a"] = (settings, _, _) =>
        {
            settings.AllFields = true;
            settings.NamesAreRegexes = false;
            settings.FieldNames = null;
            return null;
        },
        ["-r"] = (settings, _, _) =>
        {
            settings.NamesAreRegexes = true;
            return null;
        },
        ["-f"] = (settings, flag, cursor) => cursor.TakeNames(flag, names =>
        {
            settings.FieldNames = names;
            settings.AllFields = false;
        }),
    };

    /// <summary>Gets the catalogue entry of <c>sub</c>.</summary>
    public static VerbEntry Sub { get; } = Entry("sub", SubUsage, oldTextHasEscapes: false);

    /// <summary>Gets the catalogue entry of <c>gsub</c>.</summary>
    public static VerbEntry Gsub { get; } = Entry("gsub", GsubUsage, oldTextHasEscapes: false);

    /// <summary>Gets the catalogue entry of <c>ssub</c>.</summary>
    public static VerbEntry Ssub { get; } = Entry("ssub", SsubUsage, oldTextHasEscapes: true);

    private static VerbEntry Entry(string name, string usage, bool oldTextHasEscapes) =>
        new(name, usage, (arguments, verbIndex) => Parse(new VerbArgumentCursor(name, arguments, verbIndex), usage, oldTextHasEscapes));

    private static VerbParseResult Parse(VerbArgumentCursor cursor, string usage, bool oldTextHasEscapes)
    {
        Settings settings = new();
        string usageOnly = usage[..^1];
        VerbParseResult? stop = VerbFlagLoop.Run(cursor, settings, Flags, usage, notRecognizedText: usageOnly);
        if (stop is not null)
        {
            return stop;
        }

        if (!settings.ChoosesFields || !TryTakeArgument(cursor, out string oldText) || !TryTakeArgument(cursor, out string newText))
        {
            return VerbParseResult.Failed(usageOnly);
        }

        MillerValue old = MillerValue.FromString(oldTextHasEscapes ? CStyleEscapes.Replace(oldText) : oldText);
        MillerValue replacement = MillerValue.FromString(CStyleEscapes.Replace(newText));
        return VerbParseResult.Parsed(cursor.Index, surroundings => Construct(cursor.Verb, settings, old, replacement, surroundings));
    }

    private static bool TryTakeArgument(VerbArgumentCursor cursor, out string argument)
    {
        argument = cursor.AtEnd ? string.Empty : cursor.Current;
        bool taken = !cursor.AtEnd;
        cursor.Advance();
        return taken;
    }

    private static FieldValueTransformer Construct(string functionName, Settings settings, MillerValue old, MillerValue replacement, VerbSurroundings surroundings)
    {
        VerbBuiltInFunction substitute = surroundings.FindFunction(functionName, 3);
        return new FieldValueTransformer(
            FieldChooser(settings, surroundings),
            value => value.Kind == MillerValueKind.String ? substitute(value, old, replacement) : value);
    }

    private static Func<string, bool> FieldChooser(Settings settings, VerbSurroundings surroundings)
    {
        if (settings.FieldNames is null)
        {
            return _ => true;
        }

        if (!settings.NamesAreRegexes)
        {
            return settings.FieldNames.ToHashSet(StringComparer.Ordinal).Contains;
        }

        VerbBuiltInFunction matches = surroundings.FindFunction("strmatch", 2);
        MillerValue[] patterns = [.. settings.FieldNames.Select(pattern => CheckedPattern(pattern, matches))];
        return name => patterns.Any(pattern => matches(MillerValue.FromString(name), pattern).BooleanValue);
    }

    /// <summary>Tries the pattern once, so that one that does not compile stops the run before any input is read. mlr names <c>sub</c> in the message whichever of the three verbs runs.</summary>
    private static MillerValue CheckedPattern(string pattern, VerbBuiltInFunction matches)
    {
        MillerValue value = MillerValue.FromString(pattern);
        try
        {
            matches(MillerValue.Empty, value);
            return value;
        }
        catch (VerbStoppedException exception)
        {
            throw new VerbStoppedException($"mlr sub: invalid regex \"{pattern}\": {exception.StandardErrorText["mlr: ".Length..]}", exception);
        }
    }

    private sealed class Settings
    {
        public bool AllFields { get; set; }

        public bool NamesAreRegexes { get; set; }

        public IReadOnlyList<string>? FieldNames { get; set; }

        public bool ChoosesFields => this.AllFields || this.FieldNames is not null;
    }
}
