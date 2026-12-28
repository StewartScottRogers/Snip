using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Csv;
using Snip.Miller.Formats.Json;
using Snip.Miller.Formats.Markdown;
using Snip.Miller.Formats.Pprint;
using Snip.Miller.Formats.Tsv;
using Snip.Miller.Formats.Xtab;
using Snip.Miller.Options;

namespace Snip.Miller.Formats.FormatCatalogue;

/// <summary>
/// Parses Miller main flags with Snip.Miller.Options, the way <c>mlr [flags] cat</c> does, then picks the reader and
/// writer from the catalogues by the format names the flags leave and runs the input through them.
/// </summary>
internal static class MillerFlagFormats
{
    /// <summary>Runs <paramref name="input"/> through the reader and writer the flags choose.</summary>
    /// <param name="input">The input text.</param>
    /// <param name="flags">The main flags, without the verb.</param>
    /// <returns>The text the writer wrote.</returns>
    public static string Cat(string input, params string[] flags)
    {
        MillerOptions options = Parse(flags);
        JsonListInput jsonList = new();
        IRecordReader reader = RecordReaderCatalogue.Create(options.Reader.InputFileFormat, InputSettings(options.Reader, jsonList));
        IRecordWriter writer = RecordWriterCatalogue.Create(options.Writer.OutputFileFormat, OutputSettings(options.Writer, jsonList));
        return RoundTrip.Run(reader, writer, input).Records;
    }

    /// <summary>Parses the main flags followed by the <c>cat</c> verb.</summary>
    /// <param name="flags">The main flags.</param>
    /// <returns>The options.</returns>
    public static MillerOptions Parse(params string[] flags)
    {
        MillerOptionSeams seams = new(
            _ => null,
            path => MillerFileRead.Failure($"open {path}: no such file or directory"),
            (_, _, verbIndex) => MillerVerbScan.Consumed(verbIndex + 1));
        MillerCommandLine commandLine = MillerCommandLineParser.Parse([.. flags, "cat"], seams);
        Assert.AreEqual(MillerCommandLineOutcome.Run, commandLine.Outcome, commandLine.ErrorMessage);
        return commandLine.Options;
    }

    private static InputFormatSettings InputSettings(MillerReaderOptions reader, JsonListInput jsonList) => new()
    {
        Reader = new RecordReaderOptions
        {
            FieldSeparator = reader.IfsWasSpecified ? reader.Ifs : null,
            PairSeparator = reader.IpsWasSpecified ? reader.Ips : null,
            RecordSeparator = reader.IrsWasSpecified ? reader.Irs : null,
            DedupeFieldNames = reader.DedupeFieldNames,
            AllowRepeatFieldSeparator = reader.AllowRepeatIfsWasSpecified ? reader.AllowRepeatIfs : null,
        },
        Csv = new CsvReaderOptions { ImplicitHeader = reader.UseImplicitHeader, AllowRaggedInput = reader.AllowRaggedCsvInput, LazyQuotes = reader.CsvLazyQuotes, TrimLeadingSpace = reader.CsvTrimLeadingSpace },
        Tsv = new TsvInputOptions { ImplicitHeader = reader.UseImplicitHeader, AllowRaggedInput = reader.AllowRaggedCsvInput },
        Table = new TableReaderOptions { ImplicitHeader = reader.UseImplicitHeader, AllowRaggedInput = reader.AllowRaggedCsvInput },
        BarredPprintInput = reader.BarredPprintInput,
        RecutilsArrays = reader.RecutilsArrays,
        JsonList = jsonList,
    };

    private static OutputFormatSettings OutputSettings(MillerWriterOptions writer, JsonListInput jsonList) => new()
    {
        Writer = new RecordWriterOptions
        {
            FieldSeparator = writer.OfsWasSpecified ? writer.Ofs : null,
            PairSeparator = writer.OpsWasSpecified ? writer.Ops : null,
            RecordSeparator = writer.OrsWasSpecified ? writer.Ors : null,
        },
        Csv = new CsvWriterOptions { HeaderlessOutput = writer.HeaderlessOutput, QuoteAll = writer.CsvQuoteAll },
        Json = new JsonWriterOptions { VerticalStack = writer.JsonOutputMultiline, ListWrap = writer.WrapJsonOutputInOuterList, QuoteAll = writer.JvQuoteAll },
        Pprint = new PprintWriterOptions
        {
            Barred = writer.BarredPprintOutput,
            BarredUnicode = writer.BarredUseUnicode,
            RightAlignAll = writer.RightAlignedPprintOutput,
            RightAlignNumeric = writer.RightAlignNumericOutput,
            HeaderlessOutput = writer.HeaderlessOutput,
        },
        Markdown = new MarkdownWriterOptions { Aligned = writer.MarkdownAlignedOutput, RightAlignNumeric = writer.RightAlignNumericOutput },
        Xtab = new XtabWriterOptions { RightAlignValues = writer.RightAlignedXtabOutput },
        JsonList = jsonList,
    };
}
