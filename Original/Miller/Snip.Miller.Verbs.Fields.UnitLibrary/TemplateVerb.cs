namespace Snip.Miller.Verbs.Fields;

/// <summary>mlr 6.24.0's <c>template</c>: its flags, its usage and its catalogue entry (<c>pkg/transformers/template.go</c>).</summary>
internal static class TemplateVerb
{
    private const string Name = "template";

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
        ["-f"] = (settings, flag, cursor) => cursor.TakeNames(flag, names => settings.Names = names),
        ["-t"] = TakeFile,
        ["--fill-with"] = (settings, flag, cursor) => cursor.TakeText(flag, value => settings.Filler = value),
    };

    /// <summary>Gets the verb's catalogue entry.</summary>
    public static VerbEntry Entry { get; } = new(Name, Usage, Parse);

    private static VerbParseResult Parse(IReadOnlyList<string> arguments, int verbIndex, Func<string, Stream> openFile)
    {
        VerbArgumentCursor cursor = new(Name, arguments, verbIndex);
        Settings settings = new(openFile);
        VerbParseResult? stop = VerbFlagLoop.Run(cursor, settings, Flags, Usage);
        if (stop is not null)
        {
            return stop;
        }

        return settings.Names is null
            ? cursor.Error("-f or -t is required")
            : VerbParseResult.Parsed(cursor.Index, _ => new TemplateTransformer(settings.Names, MillerValue.FromString(settings.Filler)));
    }

    /// <summary>Takes <c>-t</c> and reads the file at once, as mlr does: one that cannot be read stops the run before a later flag or verb is looked at.</summary>
    private static VerbParseResult? TakeFile(Settings settings, string flag, VerbArgumentCursor cursor)
    {
        string path = string.Empty;
        VerbParseResult? missing = cursor.TakeText(flag, value => path = value);
        if (missing is not null)
        {
            return missing;
        }

        try
        {
            using Stream file = settings.OpenFile(path);
            settings.Names = TemplateFileHeader.Read(file);
            return null;
        }
        catch (Exception exception) when (exception is IOException or FormatException)
        {
            return cursor.Error($"cannot read template file: {exception.Message}");
        }
    }

    private sealed class Settings(Func<string, Stream> openFile)
    {
        public Func<string, Stream> OpenFile { get; } = openFile;

        /// <summary>Gets or sets the names of the last <c>-f</c> or <c>-t</c>, or <see langword="null"/> before there was one.</summary>
        public IReadOnlyList<string>? Names { get; set; }

        public string Filler { get; set; } = string.Empty;
    }
}
