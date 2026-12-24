using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Csv;
using Snip.Miller.Formats.FixedWidth;
using Snip.Miller.Formats.FormatCatalogue;
using Snip.Miller.Formats.Json;
using Snip.Miller.Formats.Tsv;
using Snip.Miller.Options;
using Snip.Miller.Records;

namespace Snip.Miller;

/// <summary>Makes the reader the main options name for one input, and reads it with that input's name for the errors that name it.</summary>
internal static class MillerRecordReaders
{
    /// <summary>Makes the reader for one input.</summary>
    /// <param name="options">The main options.</param>
    /// <param name="jsonList">Where the JSON reader marks a top-level array.</param>
    /// <param name="columns">The columns of fixed-width PPRINT input, from <see cref="MillerFormatSettings.Columns"/>.</param>
    /// <param name="fileName">The input's name, <c>(stdin)</c> for standard input.</param>
    /// <returns>The reader.</returns>
    public static IRecordReader Create(MillerOptions options, JsonListInput jsonList, FixedWidthColumns? columns, string fileName) =>
        RecordReaderCatalogue.Create(options.Reader.InputFileFormat, MillerFormatSettings.Input(options, jsonList, columns, fileName));

    /// <summary>Reads an input's records lazily, from a command only as far as the verbs want them; CSV, CSV-lite and TSV errors name the input.</summary>
    /// <param name="reader">The reader.</param>
    /// <param name="input">The input's text.</param>
    /// <param name="commentOutput">Where passed comments go.</param>
    /// <param name="fileName">The input's name.</param>
    /// <returns>The records.</returns>
    public static IEnumerable<MillerMap> Read(IRecordReader reader, TextReader input, TextWriter commentOutput, string fileName)
    {
        IEnumerable<MillerMap> records = ReadAll(reader, input, commentOutput, fileName);
        return input is PrepipeText text ? text.StopWhenIgnored(records) : records;
    }

    private static IEnumerable<MillerMap> ReadAll(IRecordReader reader, TextReader input, TextWriter commentOutput, string fileName) => reader switch
    {
        CsvRecordReader csv => csv.ReadRecords(input, commentOutput, fileName),
        CsvLiteRecordReader csvLite => csvLite.ReadRecords(input, commentOutput, fileName),
        TsvRecordReader tsv => tsv.ReadRecords(input, commentOutput, fileName),
        _ => reader.ReadRecords(input, commentOutput),
    };
}
