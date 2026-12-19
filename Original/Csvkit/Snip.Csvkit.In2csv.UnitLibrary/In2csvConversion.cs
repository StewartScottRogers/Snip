using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Input;
using Snip.Csvkit.In2csv.Fixed;
using Snip.Csvkit.In2csv.GeoJson;
using Snip.Csvkit.In2csv.Json;
using Snip.Csvkit.In2csv.Table;

namespace Snip.Csvkit.In2csv;

/// <summary>
/// in2csv's conversion of one text format to CSV on standard output (<c>csvkit/utilities/in2csv.py</c> lines
/// 120-175): the reader's arguments each format takes, and the converter it is given to.
/// </summary>
/// <param name="values">The parsed values.</param>
/// <param name="readerArguments">The CSV reader's arguments (<c>self.reader_kwargs</c>).</param>
/// <param name="input">The input file (<c>self.input_file</c>).</param>
/// <param name="streams">The run's streams.</param>
/// <param name="possibleTypes">The types <c>get_column_types</c> gives the <c>TypeTester</c>.</param>
/// <param name="lineNumbers">Whether <c>-l</c> asks the writer for a line number column (<c>self.writer_kwargs</c>).</param>
internal sealed class In2csvConversion(
    CommonArguments values,
    CsvReaderArguments readerArguments,
    CsvkitInputFile input,
    In2csvStreams streams,
    IReadOnlyList<AgateDataType> possibleTypes,
    bool lineNumbers)
{
    private readonly AgateWarnings warnings = new(streams.Error, CommonArguments.IsTrue(values.GetAttributeOrNone("no_header_row")));

    /// <summary>Converts the input in <paramref name="format"/> and writes the CSV.</summary>
    /// <param name="format">One of <c>csv</c>, <c>fixed</c>, <c>geojson</c>, <c>json</c> and <c>ndjson</c>.</param>
    /// <param name="schema">The <c>-s</c> schema file, given when the format is <c>fixed</c>.</param>
    public void Write(string format, CsvkitInputFile? schema)
    {
        switch (format)
        {
            case "csv":
                WriteCsv();
                break;
            case "fixed":
                WriteFixed(schema!);
                break;
            case "geojson":
                streams.Output.Write(GeoJsonConverter.Convert(string.Concat(input.Lines)));
                break;
            default:
                string? key = values.GetAttribute("key") as string;
                JsonTableReader.Read(input.Lines, key, format == "ndjson", possibleTypes, warnings).WriteCsv(streams.Output, lineNumbers);
                break;
        }
    }

    /// <summary>
    /// Lines 143-152 and 158-159: a plain copy under <c>-I</c> with no <c>-H</c>, no <c>-K</c> and <c>-y 0</c>,
    /// otherwise <c>Table.from_csv</c> then <c>to_csv</c>.
    /// </summary>
    private void WriteCsv()
    {
        bool noInference = CommonArguments.IsTrue(values.GetAttribute("no_inference"));
        bool noHeaderRow = CommonArguments.IsTrue(values.GetAttribute("no_header_row"));
        bool skipLines = CommonArguments.IsTrue(values.GetAttribute("skip_lines"));
        System.Numerics.BigInteger sniffLimit = In2csvTool.SniffLimit(values);
        if (noInference && !noHeaderRow && !skipLines && sniffLimit.IsZero)
        {
            CsvTableReader.Copy(input.Lines, readerArguments, streams.Output, lineNumbers);
            return;
        }

        CsvTableReader.Read(values.SkipLines(input.Lines), readerArguments, sniffLimit, possibleTypes, warnings).WriteCsv(streams.Output, lineNumbers);
    }

    /// <summary>
    /// Line 154: <c>fixed2csv</c>, whose <c>-K</c> lines are read from the input before the schema is (fixed.py
    /// lines 32-37), so a missing input is reported first only then.
    /// </summary>
    private void WriteFixed(CsvkitInputFile schema)
    {
        IEnumerable<string> lines = values.SkipLines(input.Lines);
        if (CommonArguments.IsTrue(values.GetAttribute("skip_lines")))
        {
            lines = [.. lines];
        }

        FixedWidthConverter.Convert(lines, schema.Lines, readerArguments.FieldSizeLimit, streams.Output);
    }
}
