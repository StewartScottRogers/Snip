using Snip.Miller.Formats.Flatten;

namespace Snip.Miller.Verbs.Nesting;

/// <summary>mlr 6.24.0's <c>flatten</c>: its flags, its usage and its catalogue entry (<c>pkg/transformers/flatten.go</c>).</summary>
internal static class FlattenVerb
{
    private const string Name = "flatten";

    private const string Usage =
        "Usage: mlr flatten [options]\n" +
        "Flattens multi-level maps to single-level ones. Example: field with name 'a'\n" +
        "and value '{\"b\": { \"c\": 4 }}' becomes name 'a.b.c' and value 4.\n" +
        "Options:\n" +
        "-f          Comma-separated list of field names to flatten (default all).\n" +
        "-s {string} Separator, defaulting to mlr --flatsep value.\n" +
        "-h|--help   Show this message.\n";

    /// <summary>Gets the verb's catalogue entry.</summary>
    public static VerbEntry Entry { get; } = new(Name, Usage, Parse);

    private static VerbParseResult Parse(IReadOnlyList<string> arguments, int verbIndex)
    {
        VerbArgumentCursor cursor = new(Name, arguments, verbIndex);
        FlattenSettings settings = new();
        return VerbFlagLoop.Run(cursor, settings, FlattenSettings.Flags, Usage)
            ?? VerbParseResult.Parsed(cursor.Index, surroundings => Construct(settings, settings.SeparatorOr(surroundings.FlattenSeparator)));
    }

    private static RecordMappingTransformer Construct(FlattenSettings settings, string separator) =>
        new(record => RecordFlattener.Flatten(record, separator, settings.FieldNames));
}
