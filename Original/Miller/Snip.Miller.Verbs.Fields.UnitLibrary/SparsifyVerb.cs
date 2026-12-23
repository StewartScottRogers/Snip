namespace Snip.Miller.Verbs.Fields;

/// <summary>mlr 6.24.0's <c>sparsify</c>: its flags, its usage and its catalogue entry (<c>pkg/transformers/sparsify.go</c>).</summary>
internal static class SparsifyVerb
{
    private const string Name = "sparsify";

    private const string Usage =
        "Usage: mlr sparsify [options]\n" +
        "Unsets fields for which the key is the empty string (or, optionally, another\n" +
        "specified value). Only makes sense with output format not being CSV or TSV.\n" +
        "Options:\n" +
        "-s {filler string} What values to remove. Defaults to the empty string.\n" +
        "-f {a,b,c}         Specify field names to be operated on; any other fields won't\n" +
        "                   be modified. The default is to modify all fields.\n" +
        "-h|--help          Show this message.\n" +
        "Example: if input is a=1,b=,c=3 then output is a=1,c=3.\n";

    private static readonly Dictionary<string, VerbFlagHandler<Settings>> Flags = new(StringComparer.Ordinal)
    {
        ["-s"] = (settings, flag, cursor) => cursor.TakeText(flag, value => settings.Filler = value),
        ["-f"] = (settings, flag, cursor) => cursor.TakeNames(flag, names => settings.Names = names.ToHashSet(StringComparer.Ordinal)),
    };

    /// <summary>Gets the verb's catalogue entry.</summary>
    public static VerbEntry Entry { get; } = new(Name, Usage, Parse);

    private static VerbParseResult Parse(IReadOnlyList<string> arguments, int verbIndex)
    {
        VerbArgumentCursor cursor = new(Name, arguments, verbIndex);
        Settings settings = new();
        return VerbFlagLoop.Run(cursor, settings, Flags, Usage)
            ?? VerbParseResult.Parsed(cursor.Index, surroundings => new SparsifyTransformer(settings.Filler, settings.Names, new ValueText(surroundings)));
    }

    private sealed class Settings
    {
        public string Filler { get; set; } = string.Empty;

        public IReadOnlySet<string>? Names { get; set; }
    }
}
