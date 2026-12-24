namespace Snip.Miller.Verbs.Fields;

/// <summary>mlr 6.24.0's <c>template</c>: its flags, its usage and its catalogue entry (<c>pkg/transformers/template.go</c>).</summary>
internal static class TemplateVerb
{
    private const string Name = "template";

    /// <summary>What a byte that is not UTF-8 has become in the text a verb gets. mlr keeps the byte, so a name with one would change without a word (ADR-0368).</summary>
    private const char ReplacementCharacter = '\uFFFD';

    private const string Usage =
        "Usage: mlr template [options]\n" +
        "Places input-record fields in the order specified by list of column names.\n" +
        "If the input record is missing a specified field, it will be filled with the fill-with.\n" +
        "If the input record possesses an unspecified field, it will be discarded.\n" +
        "Options:\n" +
        "-f {a,b,c}                  Comma-separated field names for template, e.g.\n" +
        "                            a,b,c.\n" +
        "-t {filename}               CSV file whose header line will be used for\n" +
        "                            template.\n" +
        "--fill-with {filler string} What to fill absent fields with. Defaults to the\n" +
        "                            empty string.\n" +
        "-h|--help                   Show this message.\n" +
        "Example:\n" +
        "* Specified fields are a,b,c.\n" +
        "* Input record is c=3,a=1,f=6.\n" +
        "* Output record is a=1,b=,c=3.\n";

    private static readonly Dictionary<string, VerbFlagHandler<Settings>> Flags = new(StringComparer.Ordinal)
    {
        ["-f"] = (settings, flag, cursor) => cursor.TakeNames(flag, names => settings.NameSources.Add(_ => names)),
        ["-t"] = (settings, flag, cursor) => cursor.TakeText(flag, path => settings.NameSources.Add(surroundings => ReadNames(path, surroundings))),
        ["--fill-with"] = (settings, flag, cursor) => cursor.TakeText(flag, value => settings.Filler = value),
    };

    /// <summary>Gets the verb's catalogue entry.</summary>
    public static VerbEntry Entry { get; } = new(Name, Usage, Parse);

    private static VerbParseResult Parse(IReadOnlyList<string> arguments, int verbIndex)
    {
        VerbArgumentCursor cursor = new(Name, arguments, verbIndex);
        Settings settings = new();
        VerbParseResult? stop = VerbFlagLoop.Run(cursor, settings, Flags, Usage);
        if (stop is not null)
        {
            return stop;
        }

        return settings.NameSources.Count == 0
            ? cursor.Error("-f or -t is required")
            : VerbParseResult.Parsed(cursor.Index, surroundings => Construct(settings, surroundings));
    }

    /// <summary>Makes the transformer with the names of the last flag that gave any; mlr reads the files of the ones before it too, so a missing one stops the run.</summary>
    private static TemplateTransformer Construct(Settings settings, VerbSurroundings surroundings) =>
        new(settings.NameSources.ConvertAll(source => source(surroundings))[^1], MillerValue.FromString(settings.Filler));

    private static IReadOnlyList<string> ReadNames(string path, VerbSurroundings surroundings)
    {
        VerbTextFile file = surroundings.ReadTextFile(path);
        try
        {
            IReadOnlyList<string> names = TemplateFileHeader.Read(file.Contents ?? throw new FormatException(file.ErrorText));
            return names.Any(name => name.Contains(ReplacementCharacter, StringComparison.Ordinal))
                ? throw new FormatException($"a field name in {path} has a byte that is not UTF-8, or U+FFFD, which snip cannot tell apart yet")
                : names;
        }
        catch (FormatException exception)
        {
            throw new VerbStoppedException($"mlr template: cannot read template file: {exception.Message}\n", exception);
        }
    }

    private sealed class Settings
    {
        /// <summary>Gets what each <c>-f</c> and <c>-t</c> gives as names, in the order given.</summary>
        public List<Func<VerbSurroundings, IReadOnlyList<string>>> NameSources { get; } = [];

        public string Filler { get; set; } = string.Empty;
    }
}
