using System.Numerics;
using System.Text;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Json;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Input;
using Snip.Csvkit.Arguments.Parsing;
using Snip.Csvkit.Csvjson.Geo;
using Snip.Csvkit.Csvjson.Json;
using Snip.Csvkit.Csvjson.Table;

namespace Snip.Csvkit.Csvjson;

/// <summary>
/// csvkit 2.2.0's csvjson (<c>csvkit/utilities/csvjson.py</c>, run through <c>CSVKitUtility.run</c>): converts a CSV
/// file to a JSON array of objects, an object keyed by <c>-k</c>, newline-delimited JSON with <c>--stream</c>, or
/// GeoJSON with <c>--lat</c> and <c>--lon</c>. Column types are inferred unless <c>-I</c>; with <c>--stream</c>,
/// <c>-I</c>, <c>-y 0</c> and no <c>-K</c> the rows are streamed as text without building a table.
/// </summary>
public static class CsvjsonTool
{
    /// <summary>Runs csvjson in the running process's surroundings.</summary>
    /// <param name="arguments">The arguments after the tool's name.</param>
    /// <param name="standardInput">Standard input.</param>
    /// <param name="standardOutput">Standard output.</param>
    /// <param name="standardError">Standard error.</param>
    /// <returns>The exit code: 0, 1 when an exception ended the run, 2 for an argument error.</returns>
    public static int Run(IReadOnlyList<string> arguments, TextReader standardInput, TextWriter standardOutput, TextWriter standardError) =>
        Run(arguments, standardInput, standardOutput, standardError, CsvkitToolEnvironment.FromProcess());

    /// <summary>Runs csvjson.</summary>
    /// <param name="arguments">The arguments after the tool's name.</param>
    /// <param name="standardInput">Standard input.</param>
    /// <param name="standardOutput">Standard output.</param>
    /// <param name="standardError">Standard error.</param>
    /// <param name="environment">The tool's surroundings.</param>
    /// <param name="timeProvider">The clock agate's <c>Date</c> and <c>DateTime</c> read relative dates from; the system clock when omitted.</param>
    /// <returns>The exit code: 0, 1 when an exception ended the run, 2 for an argument error.</returns>
    public static int Run(
        IReadOnlyList<string> arguments,
        TextReader standardInput,
        TextWriter standardOutput,
        TextWriter standardError,
        CsvkitToolEnvironment environment,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(standardInput);
        ArgumentNullException.ThrowIfNull(standardOutput);
        ArgumentNullException.ThrowIfNull(standardError);
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentParser parser = CsvjsonArguments.CreateParser(environment.ReadEnvironmentVariable);
        ArgumentParseOutcome outcome = parser.Parse(arguments, environment.ParserConsole);
        if (outcome.Values is null)
        {
            return WriteOutcome(outcome, standardOutput, standardError);
        }

        CommonArguments values = new(outcome.Values);
        string encoding = (string)values.GetAttribute("encoding")!;
        CsvjsonRun run = new(parser, values, standardInput, standardOutput, standardError, environment, timeProvider);
        try
        {
            return run.Main();
        }
        catch (Exception error) when (error is PythonException or DecoderFallbackException or AgateFieldSizeLimitException)
        {
            return CsvkitExceptionHandler.Report(error, CommonArguments.IsTrue(values.GetAttribute("verbose")), encoding, standardError);
        }
    }

    private static int WriteOutcome(ArgumentParseOutcome outcome, TextWriter standardOutput, TextWriter standardError)
    {
        standardOutput.Write(outcome.StandardOutput);
        standardError.Write(outcome.StandardError);
        return outcome.ExitCode;
    }

    /// <summary>One run of csvjson's <c>run</c> and <c>main</c> over parsed arguments.</summary>
    private sealed class CsvjsonRun(
        ArgumentParser parser,
        CommonArguments values,
        TextReader standardInput,
        TextWriter standardOutput,
        TextWriter standardError,
        CsvkitToolEnvironment environment,
        TimeProvider? timeProvider)
    {
        private BigInteger? Indent => values.GetAttribute("indent") as BigInteger?;

        private bool IsGeo => CsvjsonArguments.IsGiven(values, "lat") && CsvjsonArguments.IsGiven(values, "lon");

        private bool StreamOutput => CsvjsonArguments.IsGiven(values, "streamOutput");

        /// <summary><c>run</c> (cli.py lines 130-149) and <c>main</c> (csvjson.py lines 57-96).</summary>
        public int Main()
        {
            CsvReaderArguments readerArguments = values.ExtractCsvReaderArguments();
            if (CommonArguments.IsTrue(values.GetAttribute("add_bom")))
            {
                standardOutput.Write('\uFEFF');
            }

            string? argumentError = CsvjsonArguments.FindArgumentError(values);
            if (argumentError is not null)
            {
                return WriteOutcome(parser.Error(argumentError, environment.ParserConsole), standardOutput, standardError);
            }

            bool additionalInputExpected = values.AdditionalInputExpected(environment.StandardInputIsTerminal);
            if (CanStream())
            {
                if (additionalInputExpected)
                {
                    standardError.Write("No input file or piped data provided. Waiting for standard input:\n");
                }

                StreamRows(readerArguments);
                return 0;
            }

            if (additionalInputExpected)
            {
                return WriteOutcome(parser.Error(CsvjsonArguments.NoInputError, environment.ParserConsole), standardOutput, standardError);
            }

            OutputTable(readerArguments);
            return 0;
        }

        /// <summary><c>can_stream</c> (lines 103-109).</summary>
        private bool CanStream() =>
            StreamOutput
            && CsvjsonArguments.IsGiven(values, "no_inference")
            && (BigInteger)values.GetAttribute("sniff_limit")! == 0
            && !CsvjsonArguments.IsGiven(values, "skip_lines");

        private CsvkitInputFile OpenInput() =>
            CsvkitInputFile.Open(values.GetAttribute("input_path") as string, (string)values.GetAttribute("encoding")!, standardInput, environment.OpenFile);

        private CsvjsonGeoOptions GeoOptions() => new(
            (string)values.GetAttribute("lat")!,
            (string)values.GetAttribute("lon")!,
            values.GetAttribute("type") as string,
            values.GetAttribute("geometry") as string,
            values.GetAttribute("key") as string,
            values.GetAttribute("crs") as string,
            CsvjsonArguments.IsGiven(values, "zero_based"),
            CsvjsonArguments.IsGiven(values, "no_bbox"));

        private void Dump(object? data, bool newline)
        {
            new PythonJsonEncoder(standardOutput, Indent, ensureAscii: false, CsvkitJsonDefault.StrDecimal).Dump(data);
            if (newline)
            {
                standardOutput.Write('\n');
            }
        }

        /// <summary>
        /// <c>streaming_output_ndjson</c> and <c>streaming_output_ndgeojson</c> (lines 142-161): the first row read
        /// names the columns, then each row is written as it is read, as text.
        /// </summary>
        private void StreamRows(CsvReaderArguments readerArguments)
        {
            AgateCsvReader reader = readerArguments.CreateReader(OpenInput().Lines);
            IReadOnlyList<object?> columnNames = reader.ReadRow() ?? throw new PythonException("StopIteration", string.Empty);
            GeoJsonGenerator? generator = IsGeo ? new GeoJsonGenerator(new ColumnNames(columnNames, isTuple: false), GeoOptions()) : null;
            while (reader.ReadRow() is IReadOnlyList<object?> row)
            {
                Dump(generator is null ? RowObject(columnNames, row) : generator.FeatureForRow(row), newline: true);
            }
        }

        private static PythonDict RowObject(IReadOnlyList<object?> columnNames, IReadOnlyList<object?> row)
        {
            PythonDict data = new();
            for (int index = 0; index < columnNames.Count; index++)
            {
                data.Set(columnNames[index], index < row.Count ? row[index] : null);
            }

            return data;
        }

        /// <summary><c>output_json</c> and <c>output_geojson</c> (lines 124-140), over the table <c>read_csv_to_table</c> reads (lines 114-122).</summary>
        private void OutputTable(CsvReaderArguments readerArguments)
        {
            AgateTable table = ReadTable(readerArguments);
            if (!IsGeo)
            {
                AgateTableJson.Write(table, standardOutput, values.GetAttribute("key") as string, StreamOutput, Indent);
                return;
            }

            GeoJsonGenerator generator = new(new ColumnNames([.. table.ColumnNames], isTuple: true), GeoOptions());
            if (StreamOutput)
            {
                foreach (IReadOnlyList<object?> row in table.Rows)
                {
                    Dump(generator.FeatureForRow(row), newline: true);
                }

                return;
            }

            Dump(generator.GenerateFeatureCollection(table.Rows), newline: false);
        }

        private AgateTable ReadTable(CsvReaderArguments readerArguments)
        {
            CsvkitInputFile input = OpenInput();
            BigInteger sniffLimit = (BigInteger)values.GetAttribute("sniff_limit")!;
            AgateCsvTableOptions options = readerArguments.ToTableOptions() with
            {
                SkipLines = (BigInteger)values.GetAttribute("skip_lines")!,
                SniffLimit = sniffLimit == -1 ? null : sniffLimit,
            };
            AgateWarnings warnings = new(standardError, readerArguments.Header == false);
            return AgateCsvTableReader.Read(AgateCsvInput.FromLines([.. input.Lines], input.IsStandardInput, input.BufferBytes), options, ColumnTypes(), warnings);
        }

        /// <summary><c>get_column_types</c> (cli.py lines 352-389).</summary>
        private AgateTypeTester ColumnTypes()
        {
            CsvkitTypeArguments typeArguments = new(
                Blanks: CsvjsonArguments.IsGiven(values, "blanks"),
                NullValues: [.. ((IEnumerable<object?>)values.GetAttribute("null_values")!).Cast<string>()],
                NoInference: CsvjsonArguments.IsGiven(values, "no_inference"),
                Locale: (string)values.GetAttribute("locale")!,
                NoLeadingZeroes: CsvjsonArguments.IsGiven(values, "no_leading_zeroes"),
                DateFormat: values.GetAttribute("date_format") as string,
                DatetimeFormat: values.GetAttribute("datetime_format") as string);
            return CsvkitColumnTypes.Get(typeArguments, timeProvider);
        }
    }
}
