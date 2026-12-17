using static Snip.Miller.Options.MillerFlagBuilder;

namespace Snip.Miller.Options;

/// <summary>Miller's file-format flags: <c>--icsv</c>, <c>--ojson</c>, <c>--csv</c>, <c>-i</c>, <c>-o</c>, <c>--io</c>, <c>--igen</c> and the rest.</summary>
/// <remarks>Lists hold at most four lambdas each: every non-capturing lambda adds a cached-delegate branch to the method that makes it.</remarks>
internal static class MillerFileFormatFlags
{
    private static readonly HashSet<string> FormatNames = new(StringComparer.Ordinal)
    {
        "gen", "csv", "csvlite", "dkvp", "dkvpx", "json", "yaml", "dcf", "recutils", "nidx", "markdown", "pprint", "box", "tsv", "xtab",
    };

    /// <summary>Gets the section's flags.</summary>
    public static IEnumerable<MillerFlag> Flags =>
    [
        .. FormatFlags, .. SeparatorFormatFlags, .. ChoiceFlags, .. GeneratorFlags, .. StyledFormatFlags, .. CombinedFlags,
    ];

    private static IEnumerable<MillerFlag> FormatFlags =>
    [
        Input("--icsv", "csv"), Input("--icsvlite", "csvlite"), Input("--itsv", "tsv"), Input("--idkvp", "dkvp"),
        Input("--ijson", "json"), Input("--ijsonl", "json"), Input("--iyaml", "yaml"), Input("--idcf", "dcf"),
        Input("--irecutils", "recutils"), Input("--inidx", "nidx"), Input("--ixtab", "xtab"), Input("--igen", "gen"),
        Input("--imd", "markdown", "--imarkdown"), Input("--ibox", "box"),
        Output("--ocsv", "csv"), Output("--ocsvlite", "csvlite"), Output("--omd", "markdown", "--omarkdown"), Output("--obox", "box"),
        Output("--odkvp", "dkvp"), Output("--ojsonl", "jsonl"), Output("--odcf", "dcf"), Output("--orecutils", "recutils"),
        Output("--oxtab", "xtab"), Output("--opprint", "pprint"),
        Both("--md", "markdown", "--markdown"), Both("--box", "box"), Both("--csv", "csv", "-c", "--c2c"), Both("--csvlite", "csvlite"),
        Both("--tsv", "tsv", "-t", "--t2t"), Both("--dkvp", "dkvp", "--d2d"), Both("--dkvpx", "dkvpx"), Both("--dcf", "dcf"),
        Both("--recutils", "recutils"), Both("--nidx", "nidx", "--n2n"), Both("--xtab", "xtab", "--x2x"),
    ];

    private static IEnumerable<MillerFlag> SeparatorFormatFlags =>
    [
        InputWithSeparator("--itsvlite", "csvlite", "\t"),
        InputWithSeparator("--ipprint", "pprint", " "),
        OutputWithSeparator("--otsv", "tsv", "\t"),
        OutputWithSeparator("--otsvlite", "csvlite", "\t"),
        OutputWithSeparator("--onidx", "nidx", " "),
        DelimitedText("--iasv", MillerSeparatorNames.AsvFs, MillerSeparatorNames.AsvRs, true, false, "--iasvlite"),
        DelimitedText("--iusv", MillerSeparatorNames.UsvFs, MillerSeparatorNames.UsvRs, true, false, "--iusvlite"),
        DelimitedText("--oasv", MillerSeparatorNames.AsvFs, MillerSeparatorNames.AsvRs, false, true, "--oasvlite"),
        DelimitedText("--ousv", MillerSeparatorNames.UsvFs, MillerSeparatorNames.UsvRs, false, true, "--ousvlite"),
        DelimitedText("--asv", MillerSeparatorNames.AsvFs, MillerSeparatorNames.AsvRs, true, true, "--asvlite"),
        DelimitedText("--usv", MillerSeparatorNames.UsvFs, MillerSeparatorNames.UsvRs, true, true, "--usvlite"),
    ];

    private static IEnumerable<MillerFlag> ChoiceFlags =>
    [
        Valued("-i", (o, v) => o.Reader.InputFileFormat = v == "md" ? "markdown" : v),
        Valued("-o", (o, v) => o.Writer.OutputFileFormat = v == "md" ? "markdown" : v),
        Checked("--io", SetBoth),
        Switch("--recutils-arrays", o => o.Reader.RecutilsArrays = true),
    ];

    private static IEnumerable<MillerFlag> GeneratorFlags =>
    [
        Valued("--gen-field-name", (o, v) => Generator(o.Reader).GeneratorFieldName = v),
        Valued("--gen-start", (o, v) => Generator(o.Reader).GeneratorStart = v),
        Valued("--gen-step", (o, v) => Generator(o.Reader).GeneratorStep = v),
        Valued("--gen-stop", (o, v) => Generator(o.Reader).GeneratorStop = v),
    ];

    private static IEnumerable<MillerFlag> StyledFormatFlags =>
    [
        Switch("--ojson", o => Json(o.Writer, "json", true)),
        Switch("--oyaml", o => Yaml(o.Writer)),
        Switch("--xvright", o => o.Writer.RightAlignedXtabOutput = true),
        Switch("--tsvlite", o =>
        {
            InputWithIfs(o.Reader, "csvlite", "\t");
            OutputWithOfs(o.Writer, "csvlite", "\t");
        }),
    ];

    private static IEnumerable<MillerFlag> CombinedFlags =>
    [
        Switch("--json", o =>
        {
            o.Reader.InputFileFormat = "json";
            Json(o.Writer, "json", true);
        }, "-j", "--j2j"),
        Switch("--jsonl", o =>
        {
            o.Reader.InputFileFormat = "json";
            o.Writer.OutputFileFormat = "jsonl";
        }, "--l2l"),
        Switch("--yaml", o =>
        {
            o.Reader.InputFileFormat = "yaml";
            Yaml(o.Writer);
        }, "--y2y"),
        Switch("--pprint", o =>
        {
            InputWithIfs(o.Reader, "pprint", " ");
            o.Writer.OutputFileFormat = "pprint";
        }, "--p2p"),
    ];

    /// <summary>Sets the input format and the input field separator.</summary>
    internal static void InputWithIfs(MillerReaderOptions reader, string format, string ifs)
    {
        reader.InputFileFormat = format;
        reader.Ifs = ifs;
        reader.IfsWasSpecified = true;
    }

    /// <summary>Sets the output format and the output field separator.</summary>
    internal static void OutputWithOfs(MillerWriterOptions writer, string format, string ofs)
    {
        writer.OutputFileFormat = format;
        writer.Ofs = ofs;
        writer.OfsWasSpecified = true;
    }

    /// <summary>Sets JSON output with its list wrapping and stacking.</summary>
    internal static void Json(MillerWriterOptions writer, string format, bool wrapAndStack)
    {
        writer.OutputFileFormat = format;
        writer.WrapJsonOutputInOuterList = wrapAndStack;
        writer.JsonOutputMultiline = wrapAndStack;
    }

    /// <summary>Sets YAML output wrapped in an outer list.</summary>
    internal static void Yaml(MillerWriterOptions writer)
    {
        writer.OutputFileFormat = "yaml";
        writer.WrapYamlOutputInOuterList = true;
    }

    private static MillerFlag InputWithSeparator(string name, string format, string ifs)
        => Switch(name, o => InputWithIfs(o.Reader, format, ifs));

    private static MillerFlag OutputWithSeparator(string name, string format, string ofs)
        => Switch(name, o => OutputWithOfs(o.Writer, format, ofs));

    private static MillerFlag DelimitedText(string name, string fs, string rs, bool input, bool output, string altName)
        => Switch(name, o =>
        {
            if (input)
            {
                InputWithIfs(o.Reader, "csvlite", fs);
                o.Reader.Irs = rs;
                o.Reader.IrsWasSpecified = true;
            }

            if (output)
            {
                OutputWithOfs(o.Writer, "csvlite", fs);
                o.Writer.Ors = rs;
                o.Writer.OrsWasSpecified = true;
            }
        }, altName);

    private static string? SetBoth(MillerOptions options, string format)
    {
        if (!FormatNames.Contains(format))
        {
            return $"mlr: unrecognized I/O format \"{format}\".";
        }

        options.Reader.InputFileFormat = format;
        options.Writer.OutputFileFormat = format;
        return null;
    }

    private static MillerReaderOptions Generator(MillerReaderOptions reader)
    {
        reader.InputFileFormat = "gen";
        return reader;
    }
}
