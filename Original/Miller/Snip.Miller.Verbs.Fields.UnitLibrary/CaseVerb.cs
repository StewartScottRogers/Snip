using Snip.Miller.Verbs.Fields.LetterCase;

namespace Snip.Miller.Verbs.Fields;

/// <summary>mlr 6.24.0's <c>case</c>: its flags, its usage and its catalogue entry (<c>pkg/transformers/case.go</c>).</summary>
internal static class CaseVerb
{
    private const string Name = "case";

    private const string Usage =
        "Usage: mlr case [options]\n" +
        "Uppercases strings in record keys and/or values.\n" +
        "Options:\n" +
        "-k         Case only keys, not keys and values.\n" +
        "-v         Case only values, not keys and values.\n" +
        "-f {a,b,c} Specify which field names to case (default: all).\n" +
        "-u         Convert to uppercase.\n" +
        "-l         Convert to lowercase.\n" +
        "-s         Convert to sentence case (capitalize first letter).\n" +
        "-t         Convert to title case (capitalize words).\n" +
        "-h|--help  Show this message.\n";

    private static readonly Dictionary<string, VerbFlagHandler<Settings>> Flags = new(StringComparer.Ordinal)
    {
        ["-k"] = (settings, _, _) => settings.Take(FieldPart.Names),
        ["-v"] = (settings, _, _) => settings.Take(FieldPart.Values),
        ["-f"] = (settings, flag, cursor) => cursor.TakeNames(flag, names => settings.Names = names.ToHashSet(StringComparer.Ordinal)),
        ["-u"] = (settings, _, _) => settings.Take(WordCaser.ToUpper),
        ["-l"] = (settings, _, _) => settings.Take(WordCaser.ToLower),
        ["-s"] = (settings, _, _) => settings.Take(WordCaser.ToSentence),
        ["-t"] = (settings, _, _) => settings.Take(WordCaser.ToTitle),
    };

    /// <summary>Gets the verb's catalogue entry.</summary>
    public static VerbEntry Entry { get; } = new(Name, Usage, Parse);

    private static VerbParseResult Parse(IReadOnlyList<string> arguments, int verbIndex)
    {
        VerbArgumentCursor cursor = new(Name, arguments, verbIndex);
        Settings settings = new();
        return VerbFlagLoop.Run(cursor, settings, Flags, Usage) ?? VerbParseResult.Parsed(cursor.Index, _ => Construct(settings));
    }

    private static FieldTextTransformer Construct(Settings settings) => new(
        settings.Style ?? throw new VerbStoppedException("mlr case: case option must be specified using one of -u, -l, -s, -t\n"),
        settings.Part,
        settings.Names);

    private sealed class Settings
    {
        public FieldPart Part { get; private set; }

        public IReadOnlySet<string>? Names { get; set; }

        public Func<string, string>? Style { get; private set; }

        public VerbParseResult? Take(FieldPart part)
        {
            this.Part = part;
            return null;
        }

        public VerbParseResult? Take(Func<string, string> style)
        {
            this.Style = style;
            return null;
        }
    }
}
