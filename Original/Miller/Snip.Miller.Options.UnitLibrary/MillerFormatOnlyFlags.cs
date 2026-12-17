using static Snip.Miller.Options.MillerFlagBuilder;

namespace Snip.Miller.Options;

/// <summary>Miller's flags for one format family: the CSV/TSV-only, JSON-only, PPRINT-only, Markdown-only and DKVP-only sections.</summary>
/// <remarks>Lists hold at most four lambdas each: every non-capturing lambda adds a cached-delegate branch to the method that makes it.</remarks>
internal static class MillerFormatOnlyFlags
{
    /// <summary>Gets the sections' flags.</summary>
    public static IEnumerable<MillerFlag> Flags =>
    [
        .. CsvHeaderFlags, .. CsvQuotingFlags, .. JsonStackFlags, .. JsonListFlags, .. PprintAlignmentFlags, .. PprintBarFlags, .. FixedWidthAndMarkdownFlags,
    ];

    private static IEnumerable<MillerFlag> CsvHeaderFlags =>
    [
        Switch("--no-implicit-csv-header", o => o.Reader.UseImplicitHeader = false, "--no-implicit-tsv-header"),
        Switch("--implicit-csv-header", o => o.Reader.UseImplicitHeader = true, "--headerless-csv-input", "--hi", "--implicit-tsv-header"),
        Switch("--headerless-csv-output", o => o.Writer.HeaderlessOutput = true, "--ho", "--headerless-tsv-output"),
        Switch("-N", o =>
        {
            o.Reader.UseImplicitHeader = true;
            o.Writer.HeaderlessOutput = true;
        }),
    ];

    private static IEnumerable<MillerFlag> CsvQuotingFlags =>
    [
        Switch("--allow-ragged-csv-input", o => o.Reader.AllowRaggedCsvInput = true, "--ragged", "--allow-ragged-tsv-input"),
        Switch("--lazy-quotes", o => o.Reader.CsvLazyQuotes = true),
        Switch("--csv-trim-leading-space", o => o.Reader.CsvTrimLeadingSpace = true),
        Switch("--quote-all", o => o.Writer.CsvQuoteAll = true),
    ];

    private static IEnumerable<MillerFlag> JsonStackFlags =>
    [
        Switch("--jvstack", o => o.Writer.JsonOutputMultiline = true),
        Switch("--no-jvstack", o => o.Writer.JsonOutputMultiline = false),
        Switch("--jvquoteall", o => o.Writer.JvQuoteAll = true),
        Switch("--no-auto-unsparsify", o => o.Writer.NoAutoUnsparsify = true),
    ];

    private static IEnumerable<MillerFlag> JsonListFlags =>
    [
        Switch("--jlistwrap", o => o.Writer.WrapJsonOutputInOuterList = true, "--jl"),
        Switch("--no-jlistwrap", o => o.Writer.WrapJsonOutputInOuterList = false),
        Switch("--yarray", o => o.Writer.WrapYamlOutputInOuterList = true, "--ya"),
        Switch("--no-yarray", o => o.Writer.WrapYamlOutputInOuterList = false),
    ];

    private static IEnumerable<MillerFlag> PprintAlignmentFlags =>
    [
        Switch("--right", o => o.Writer.RightAlignedPprintOutput = true),
        Switch("--right-align-numeric", o => o.Writer.RightAlignNumericOutput = true),
        Switch("--barred", o => o.Writer.BarredPprintOutput = true, "--barred-output"),

        // Upstream's --incr-key sets barred PPRINT output (measured: --incr-key --opprint bars).
        Switch("--incr-key", o => o.Writer.BarredPprintOutput = true),
    ];

    private static IEnumerable<MillerFlag> PprintBarFlags =>
    [
        Switch("--barred-unicode", o =>
        {
            o.Writer.BarredPprintOutput = true;
            o.Writer.BarredUseUnicode = true;
        }),
        Switch("--barred-input", o =>
        {
            o.Reader.BarredPprintInput = true;
            o.Reader.Ifs = "|";
        }),
    ];

    private static IEnumerable<MillerFlag> FixedWidthAndMarkdownFlags =>
    [
        Valued("--fixed", (o, v) => o.Reader.FixedWidthSpec = v),
        Switch("--fw", o => o.Reader.FixedWidthSpec = "left-align-multi-word"),
        Switch("--omd-aligned", o =>
        {
            o.Writer.OutputFileFormat = "markdown";
            o.Writer.MarkdownAlignedOutput = true;
        }, "--omarkdown-aligned"),
        new MillerFlag("--md-aligned", ["--markdown-aligned"], ParseMarkdownAligned),
    ];

    private static MillerFlagResult ParseMarkdownAligned(MillerFlagInput input)
    {
        MillerReaderOptions reader = input.Options.Reader;
        MillerWriterOptions writer = input.Options.Writer;
        if (reader.InputFormatSetByFlag != "" && reader.InputFormatBeforeThisFlag != "markdown")
        {
            return MillerFlagResult.Error(
                $"mlr: --md-aligned would override the input format already set by {reader.InputFormatSetByFlag} (\"{reader.InputFormatBeforeThisFlag}\"); "
                + "use --omd-aligned for aligned markdown output only, or drop one of these flags");
        }

        if (writer.OutputFormatSetByFlag != "" && writer.OutputFormatBeforeThisFlag != "markdown")
        {
            return MillerFlagResult.Error(
                $"mlr: --md-aligned would override the output format already set by {writer.OutputFormatSetByFlag} (\"{writer.OutputFormatBeforeThisFlag}\"); "
                + "use --imd for markdown input only, or drop one of these flags");
        }

        reader.InputFileFormat = "markdown";
        writer.OutputFileFormat = "markdown";
        writer.MarkdownAlignedOutput = true;
        return MillerFlagResult.Advance(input.Index + 1);
    }
}
