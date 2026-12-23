namespace Snip.Miller.Verbs.Fields;

/// <summary>mlr 6.24.0's <c>unspace</c>: its flags, its usage and its catalogue entry (<c>pkg/transformers/unspace.go</c>).</summary>
internal static class UnspaceVerb
{
    private const string Name = "unspace";

    private const string Usage =
        "Usage: mlr unspace [options]\n" +
        "Replaces spaces in record keys and/or values with _. This is helpful for PPRINT output.\n" +
        "Options:\n" +
        "-f {x}    Replace spaces with specified filler character. Default \"_\".\n" +
        "-k        Unspace only keys, not keys and values.\n" +
        "-v        Unspace only values, not keys and values.\n" +
        "-h|--help Show this message.\n";

    private static readonly Dictionary<string, VerbFlagHandler<Settings>> Flags = new(StringComparer.Ordinal)
    {
        ["-f"] = (settings, flag, cursor) => cursor.TakeText(flag, value => settings.Filler = value),
        ["-k"] = (settings, _, _) => settings.Take(FieldPart.Names),
        ["-v"] = (settings, _, _) => settings.Take(FieldPart.Values),
    };

    /// <summary>Gets the verb's catalogue entry.</summary>
    public static VerbEntry Entry { get; } = new(Name, Usage, Parse);

    private static VerbParseResult Parse(IReadOnlyList<string> arguments, int verbIndex)
    {
        VerbArgumentCursor cursor = new(Name, arguments, verbIndex);
        Settings settings = new();
        return VerbFlagLoop.Run(cursor, settings, Flags, Usage)
            ?? VerbParseResult.Parsed(cursor.Index, _ => new FieldTextTransformer(text => text.Replace(" ", settings.Filler, StringComparison.Ordinal), settings.Part, names: null));
    }

    private sealed class Settings
    {
        public string Filler { get; set; } = "_";

        public FieldPart Part { get; private set; }

        public VerbParseResult? Take(FieldPart part)
        {
            this.Part = part;
            return null;
        }
    }
}
