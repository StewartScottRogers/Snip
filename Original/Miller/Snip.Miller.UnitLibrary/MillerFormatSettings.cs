using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Csv;
using Snip.Miller.Formats.FixedWidth;
using Snip.Miller.Formats.FormatCatalogue;
using Snip.Miller.Formats.Gen;
using Snip.Miller.Formats.Json;
using Snip.Miller.Formats.Markdown;
using Snip.Miller.Formats.Pprint;
using Snip.Miller.Formats.Tsv;
using Snip.Miller.Formats.Xtab;
using Snip.Miller.Options;
using Snip.Miller.Records;

namespace Snip.Miller;

/// <summary>
/// Turns the main options (<see cref="MillerReaderOptions"/>, <see cref="MillerWriterOptions"/>) into the settings the
/// format catalogues make readers and writers from: a separator no flag set takes the format's default, and backslash
/// sequences in separators are decoded.
/// </summary>
internal static class MillerFormatSettings
{
    /// <summary>Makes a reader's settings.</summary>
    /// <param name="options">The main options.</param>
    /// <param name="jsonList">Where the JSON reader marks a top-level array, shared with the writer.</param>
    /// <param name="columns">The columns of fixed-width PPRINT input, from <see cref="Columns"/>, shared by the readers of all of a run's inputs.</param>
    /// <param name="fileName">The input's name, <c>(stdin)</c> for standard input, which PPRINT and Markdown errors name.</param>
    /// <param name="goesOnAfterRowError">What the reader asks after a row it cannot read (<see cref="RecordReaderOptions.GoesOnAfterRowError"/>).</param>
    /// <returns>The settings.</returns>
    public static InputFormatSettings Input(MillerOptions options, JsonListInput jsonList, FixedWidthColumns? columns, string fileName, Func<MillerFormatException, bool>? goesOnAfterRowError = null)
    {
        MillerReaderOptions reader = options.Reader;
        return new()
        {
            Reader = ReaderOptions(options) with { GoesOnAfterRowError = goesOnAfterRowError },
            Csv = new CsvReaderOptions { ImplicitHeader = reader.UseImplicitHeader, AllowRaggedInput = reader.AllowRaggedCsvInput, SkipTrivialLines = reader.SkipTrivialRecords, LazyQuotes = reader.CsvLazyQuotes, TrimLeadingSpace = reader.CsvTrimLeadingSpace },
            Tsv = new TsvInputOptions { ImplicitHeader = reader.UseImplicitHeader, AllowRaggedInput = reader.AllowRaggedCsvInput, SkipTrivialLines = reader.SkipTrivialRecords },
            Table = new TableReaderOptions { ImplicitHeader = reader.UseImplicitHeader, AllowRaggedInput = reader.AllowRaggedCsvInput, FileName = fileName },
            BarredPprintInput = reader.BarredPprintInput,
            FixedWidthColumns = columns,
            Gen = new GenReaderOptions { FieldName = reader.GeneratorFieldName, Start = reader.GeneratorStart, Step = reader.GeneratorStep, Stop = reader.GeneratorStop },
            RecutilsArrays = reader.RecutilsArrays,
            JsonList = jsonList,
        };
    }

    /// <summary>Makes the columns of fixed-width PPRINT input, once for all of a run's inputs, as mlr keeps them from one file to the next.</summary>
    /// <param name="reader">The input options.</param>
    /// <returns>The columns, or <see langword="null"/> when <c>--fixed</c> and <c>--fw</c> are not given or the <c>--fixed</c> value is empty.</returns>
    public static FixedWidthColumns? Columns(MillerReaderOptions reader) =>
        string.IsNullOrEmpty(reader.FixedWidthSpec) ? null : new FixedWidthColumns(reader.FixedWidthSpec);

    /// <summary>Makes a writer's settings.</summary>
    /// <param name="writer">The output options.</param>
    /// <param name="jsonList">Whether the JSON input held a top-level array, shared with the reader.</param>
    /// <param name="fieldText">What the writer passes each field name and value through.</param>
    /// <returns>The settings.</returns>
    public static OutputFormatSettings Output(MillerWriterOptions writer, JsonListInput jsonList, FieldTextStyle fieldText) => new()
    {
        Writer = WriterOptions(writer) with { FieldText = fieldText },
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
        YamlListWrap = writer.WrapYamlOutputInOuterList,
        JsonList = jsonList,
    };

    /// <summary>Gives the style of the names and values in the records that end the chain: their colours, and at a terminal their control characters as text, unless <c>--pass-terminal-escapes</c> was given.</summary>
    /// <param name="options">The main options.</param>
    /// <param name="isTerminal">Whether the records go to a terminal.</param>
    /// <param name="colours">Their colours, or <see langword="null"/> for none.</param>
    /// <returns>The style.</returns>
    public static FieldTextStyle FieldText(MillerOptions options, bool isTerminal, MillerTextColours? colours) =>
        new() { ControlCharactersAsText = isTerminal && !options.PassTerminalEscapes, Colours = colours };

    /// <summary>Decodes a separator a flag set, or gives <see langword="null"/> for the format's default.</summary>
    /// <param name="value">The separator as the options hold it.</param>
    /// <param name="specified">Whether a flag set it.</param>
    /// <returns>The separator, or <see langword="null"/>.</returns>
    public static string? Separator(string value, bool specified) => specified ? SeparatorNames.Resolve(value) : null;

    private static RecordReaderOptions ReaderOptions(MillerOptions options)
    {
        MillerReaderOptions reader = options.Reader;
        return new()
        {
            FieldSeparator = reader.IfsRegex is null ? Separator(reader.Ifs, reader.IfsWasSpecified) : null,
            PairSeparator = reader.IpsRegex is null ? Separator(reader.Ips, reader.IpsWasSpecified) : null,
            RecordSeparator = Separator(reader.Irs, reader.IrsWasSpecified),
            AllowRepeatFieldSeparator = reader.AllowRepeatIfsWasSpecified ? reader.AllowRepeatIfs : null,
            FieldSeparatorRegex = reader.IfsRegex,
            PairSeparatorRegex = reader.IpsRegex,
            Comments = Comments(reader.CommentHandling),
            CommentPrefix = reader.CommentString.Length == 0 ? "#" : reader.CommentString,
            DedupeFieldNames = reader.DedupeFieldNames,
            InferType = MillerTypeInferrer.For(options),
            RecordsPerBatch = reader.RecordsPerBatch,
        };
    }

    private static RecordWriterOptions WriterOptions(MillerWriterOptions writer) => new()
    {
        FieldSeparator = Separator(writer.Ofs, writer.OfsWasSpecified),
        PairSeparator = Separator(writer.Ops, writer.OpsWasSpecified),
        RecordSeparator = Separator(writer.Ors, writer.OrsWasSpecified),
    };

    private static CommentHandling Comments(MillerCommentHandling handling) => handling switch
    {
        MillerCommentHandling.SkipComments => CommentHandling.Skip,
        MillerCommentHandling.PassComments => CommentHandling.Pass,
        _ => CommentHandling.None,
    };
}
