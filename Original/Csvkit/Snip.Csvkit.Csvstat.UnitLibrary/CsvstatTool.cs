using System.Globalization;
using System.Numerics;
using System.Text;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Input;
using Snip.Csvkit.Arguments.Parsing;
using Snip.Csvkit.Csvstat.Reports;

namespace Snip.Csvkit.Csvstat;

/// <summary>
/// csvkit 2.2.0's csvstat (<c>csvkit/utilities/csvstat.py</c>, run through <c>CSVKitUtility.run</c>): reads the input
/// into an agate table with inferred column types and prints each column's statistics as text, CSV (<c>--csv</c>) or
/// JSON (<c>--json</c>), or one statistic per column (<c>--mean</c> and the others), or the row count (<c>--count</c>),
/// or the column names (<c>-n</c>).
/// </summary>
public static class CsvstatTool
{
    /// <summary>Runs csvstat in the running process's surroundings.</summary>
    /// <param name="arguments">The arguments after the tool's name.</param>
    /// <param name="standardInput">Standard input.</param>
    /// <param name="standardOutput">Standard output.</param>
    /// <param name="standardError">Standard error.</param>
    /// <returns>The exit code: 0, 1 when an exception ended the run, 2 for an argument error.</returns>
    public static int Run(IReadOnlyList<string> arguments, TextReader standardInput, TextWriter standardOutput, TextWriter standardError) =>
        Run(arguments, standardInput, standardOutput, standardError, CsvkitToolEnvironment.FromProcess());

    /// <summary>Runs csvstat.</summary>
    /// <param name="arguments">The arguments after the tool's name.</param>
    /// <param name="standardInput">Standard input.</param>
    /// <param name="standardOutput">Standard output.</param>
    /// <param name="standardError">Standard error.</param>
    /// <param name="environment">The tool's surroundings.</param>
    /// <returns>The exit code: 0, 1 when an exception ended the run, 2 for an argument error.</returns>
    public static int Run(IReadOnlyList<string> arguments, TextReader standardInput, TextWriter standardOutput, TextWriter standardError, CsvkitToolEnvironment environment) =>
        Run(arguments, standardInput, standardOutput, standardError, environment, TimeProvider.System);

    /// <summary>Runs csvstat with the clock <c>DateTime</c> reads today's date from.</summary>
    internal static int Run(IReadOnlyList<string> arguments, TextReader standardInput, TextWriter standardOutput, TextWriter standardError, CsvkitToolEnvironment environment, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(standardInput);
        ArgumentNullException.ThrowIfNull(standardOutput);
        ArgumentNullException.ThrowIfNull(standardError);
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentParser parser = CsvstatArguments.CreateParser(environment.ReadEnvironmentVariable);
        ArgumentParseOutcome outcome = parser.Parse(arguments, environment.ParserConsole);
        if (outcome.Values is null)
        {
            return WriteOutcome(outcome, standardOutput, standardError);
        }

        CommonArguments values = new(outcome.Values);
        string encoding = (string)values.GetAttribute("encoding")!;
        try
        {
            return Stat(parser, values, new CsvstatStreams(standardInput, standardOutput, standardError), environment, timeProvider);
        }
        catch (Exception error) when (error is PythonException or DecoderFallbackException or AgateFieldSizeLimitException or NotSupportedException)
        {
            return CsvkitExceptionHandler.Report(AsPythonException(error), CommonArguments.IsTrue(values.GetAttribute("verbose")), encoding, standardError);
        }
    }

    /// <summary>The exception as Python names it: agate's <c>FieldSizeLimitError</c> for <see cref="AgateFieldSizeLimitException"/>.</summary>
    internal static Exception AsPythonException(Exception error) =>
        error is AgateFieldSizeLimitException ? new PythonException("agate.exceptions.FieldSizeLimitError", error.Message) : error;

    private static int WriteOutcome(ArgumentParseOutcome outcome, TextWriter standardOutput, TextWriter standardError)
    {
        standardOutput.Write(outcome.StandardOutput);
        standardError.Write(outcome.StandardError);
        return outcome.ExitCode;
    }

    /// <summary><c>run</c> (cli.py lines 130-149) and <c>main</c> (csvstat.py lines 151-182).</summary>
    private static int Stat(ArgumentParser parser, CommonArguments values, CsvstatStreams streams, CsvkitToolEnvironment environment, TimeProvider timeProvider)
    {
        CsvReaderArguments readerArguments = values.ExtractCsvReaderArguments();
        CsvkitInputFile inputFile = CsvkitInputFile.Open(values.GetAttribute("input_path") as string, (string)values.GetAttribute("encoding")!, streams.Input, environment.OpenFile);
        if (CommonArguments.IsTrue(values.GetAttribute("add_bom")))
        {
            streams.Output.Write('\uFEFF');
        }

        if (CommonArguments.IsTrue(values.GetAttribute("names_only")))
        {
            ColumnNameListing.Print(values, readerArguments, inputFile.Lines, streams.Output);
            return 0;
        }

        string? error = values.AdditionalInputExpected(environment.StandardInputIsTerminal) ? CsvstatArguments.NoInputError : OperationError(values);
        if (error is not null)
        {
            return WriteOutcome(parser.Error(error, environment.ParserConsole), streams.Output, streams.Error);
        }

        if (CommonArguments.IsTrue(values.GetAttribute("count_only")))
        {
            streams.Output.Write(string.Create(CultureInfo.InvariantCulture, $"{CountRows(values, readerArguments, inputFile)}\n"));
            return 0;
        }

        AgateTable table = ReadTable(values, readerArguments, inputFile, streams.Error, timeProvider);
        IReadOnlyList<int> columnIds = ColumnIdentifiers.Parse(values.GetAttribute("columns") as string, new ColumnNames([.. table.ColumnNames], isTuple: true), values.GetColumnOffset());
        Report(values, table, columnIds, streams.Output);
        return 0;
    }

    /// <summary>csvstat.py lines 159-172: one statistic at most, and none beside <c>--csv</c>, <c>--json</c> or <c>--count</c>.</summary>
    private static string? OperationError(CommonArguments values)
    {
        int operations = CsvstatArguments.RequestedOperations(values).Count;
        if (operations > 1)
        {
            return CsvstatArguments.OneOperationError;
        }

        string? conflicting = operations == 0 ? null : new[] { ("csv_output", "--csv"), ("json_output", "--json"), ("count_only", "--count") }
            .Where(option => CommonArguments.IsTrue(values.GetAttribute(option.Item1)))
            .Select(option => option.Item2)
            .FirstOrDefault();
        return conflicting is null ? null : $"You may not specify {conflicting} and an operation (--mean, --median, etc) at the same time.";
    }

    /// <summary>
    /// csvstat.py lines 174-182: <c>len(list(agate.csv.reader(self.skip_lines(), **self.reader_kwargs)))</c>, less the
    /// header row unless <c>-H</c> (so an empty input counts -1).
    /// </summary>
    private static BigInteger CountRows(CommonArguments values, CsvReaderArguments readerArguments, CsvkitInputFile inputFile)
    {
        AgateCsvReader reader = readerArguments.CreateReader(values.SkipLines(inputFile.Lines));
        BigInteger count = 0;
        while (reader.ReadRow() is not null)
        {
            count++;
        }

        return CommonArguments.IsTrue(values.GetAttribute("no_header_row")) ? count : count - 1;
    }

    /// <summary>csvstat.py lines 184-191: <c>agate.Table.from_csv</c> with <c>-K</c>, <c>-y</c> and the inferred column types.</summary>
    private static AgateTable ReadTable(CommonArguments values, CsvReaderArguments readerArguments, CsvkitInputFile inputFile, TextWriter standardError, TimeProvider timeProvider)
    {
        AgateTypeTester tester = CsvkitColumnTypes.Get(CsvstatArguments.TypeArguments(values), timeProvider);
        AgateCsvTableOptions options = readerArguments.ToTableOptions() with
        {
            SkipLines = (BigInteger)values.GetAttribute("skip_lines")!,
            SniffLimit = CsvstatArguments.SniffLimit(values),
        };
        AgateWarnings warnings = new(standardError, readerArguments.Header == false);
        return AgateCsvTableReader.Read(AgateCsvInput.FromLines([.. inputFile.Lines], inputFile.IsStandardInput), options, tester, warnings);
    }

    /// <summary>csvstat.py lines 199-222: one statistic per column, or all of them as text, CSV or JSON.</summary>
    private static void Report(CommonArguments values, AgateTable table, IReadOnlyList<int> columnIds, TextWriter output)
    {
        bool jsonOutput = CommonArguments.IsTrue(values.GetAttribute("json_output"));
        CsvstatOptions options = new((string)values.GetAttribute("decimal_format")!, CommonArguments.IsTrue(values.GetAttribute("no_grouping_separator")), jsonOutput, CsvstatArguments.FrequencyCount(values));
        IReadOnlyList<CsvstatOperation> operations = CsvstatArguments.RequestedOperations(values);
        if (operations.Count > 0)
        {
            foreach (int columnId in columnIds)
            {
                CsvstatTextReport.PrintOne(table, columnId, operations[0], columnIds.Count != 1, options, output);
            }

            return;
        }

        Dictionary<int, IReadOnlyDictionary<string, object?>> statistics = [];
        foreach (int columnId in columnIds)
        {
            statistics[columnId] = CsvstatStatistics.CalculateAll(table, columnId, options);
        }

        if (CommonArguments.IsTrue(values.GetAttribute("csv_output")))
        {
            CsvstatCsvReport.Print(table, columnIds, statistics, output);
        }
        else if (jsonOutput)
        {
            CsvstatJsonReport.Print(table, columnIds, statistics, values.GetAttribute("indent") as BigInteger?, output);
        }
        else
        {
            CsvstatTextReport.PrintStats(table, columnIds, statistics, options, output);
        }
    }

    /// <summary>The tool's standard streams.</summary>
    private sealed record CsvstatStreams(TextReader Input, TextWriter Output, TextWriter Error);
}
