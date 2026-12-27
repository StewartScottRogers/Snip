using System.Numerics;
using System.Text;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Input;
using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Csvsort;

/// <summary>
/// csvkit 2.2.0's csvsort (<c>csvkit/utilities/csvsort.py</c>, run through <c>CSVKitUtility.run</c>): reads the
/// input into an agate table with inferred column types (all text with <c>-I</c>), sorts its rows by the
/// <c>-c</c> columns (default all) with nulls last, descending with <c>-r</c>, ignoring case with <c>-i</c>,
/// and writes it as CSV; or lists the column names with <c>-n</c>.
/// </summary>
public static class CsvsortTool
{
    /// <summary>Runs csvsort in the running process's surroundings.</summary>
    /// <param name="arguments">The arguments after the tool's name.</param>
    /// <param name="standardInput">Standard input.</param>
    /// <param name="standardOutput">Standard output.</param>
    /// <param name="standardError">Standard error.</param>
    /// <returns>The exit code: 0, 1 when an exception ended the run, 2 for an argument error.</returns>
    public static int Run(IReadOnlyList<string> arguments, TextReader standardInput, TextWriter standardOutput, TextWriter standardError) =>
        Run(arguments, standardInput, standardOutput, standardError, CsvkitToolEnvironment.FromProcess());

    /// <summary>Runs csvsort.</summary>
    /// <param name="arguments">The arguments after the tool's name.</param>
    /// <param name="standardInput">Standard input.</param>
    /// <param name="standardOutput">Standard output.</param>
    /// <param name="standardError">Standard error.</param>
    /// <param name="environment">The tool's surroundings.</param>
    /// <returns>The exit code: 0, 1 when an exception ended the run, 2 for an argument error.</returns>
    public static int Run(IReadOnlyList<string> arguments, TextReader standardInput, TextWriter standardOutput, TextWriter standardError, CsvkitToolEnvironment environment) =>
        Run(arguments, standardInput, standardOutput, standardError, environment, TimeProvider.System);

    /// <summary>Runs csvsort with the clock <c>DateTime</c> reads today's date from.</summary>
    internal static int Run(IReadOnlyList<string> arguments, TextReader standardInput, TextWriter standardOutput, TextWriter standardError, CsvkitToolEnvironment environment, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(standardInput);
        ArgumentNullException.ThrowIfNull(standardOutput);
        ArgumentNullException.ThrowIfNull(standardError);
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentParser parser = CsvsortArguments.CreateParser(environment.ReadEnvironmentVariable);
        ArgumentParseOutcome outcome = parser.Parse(arguments, environment.ParserConsole);
        if (outcome.Values is null)
        {
            return WriteOutcome(outcome, standardOutput, standardError);
        }

        CommonArguments values = new(outcome.Values);
        string encoding = (string)values.GetAttribute("encoding")!;
        try
        {
            return Sort(parser, values, new CsvsortStreams(standardInput, standardOutput, standardError), environment, timeProvider);
        }
        catch (Exception error) when (error is PythonException or DecoderFallbackException or AgateFieldSizeLimitException)
        {
            return CsvkitExceptionHandler.Report(AsPythonException(error), CommonArguments.IsTrue(values.GetAttribute("verbose")), encoding, standardError);
        }
    }

    /// <summary>
    /// The exception as Python names it: agate's <c>FieldSizeLimitError</c> (<c>agate/exceptions.py</c>) for
    /// <see cref="AgateFieldSizeLimitException"/>. <see cref="CsvkitExceptionHandler"/> would give it the same name.
    /// </summary>
    internal static Exception AsPythonException(Exception error) =>
        error is AgateFieldSizeLimitException ? new PythonException("agate.exceptions.FieldSizeLimitError", error.Message) : error;

    private static int WriteOutcome(ArgumentParseOutcome outcome, TextWriter standardOutput, TextWriter standardError)
    {
        standardOutput.Write(outcome.StandardOutput);
        standardError.Write(outcome.StandardError);
        return outcome.ExitCode;
    }

    /// <summary><c>run</c> (cli.py lines 130-149) and <c>main</c> (csvsort.py lines 45-70).</summary>
    private static int Sort(ArgumentParser parser, CommonArguments values, CsvsortStreams streams, CsvkitToolEnvironment environment, TimeProvider timeProvider)
    {
        CsvReaderArguments readerArguments = values.ExtractCsvReaderArguments();
        bool lineNumbers = values.ExtractCsvWriterLineNumbers();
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

        if (values.AdditionalInputExpected(environment.StandardInputIsTerminal))
        {
            return WriteOutcome(parser.Error(CsvsortArguments.NoInputError, environment.ParserConsole), streams.Output, streams.Error);
        }

        AgateTypeTester tester = CsvkitColumnTypes.Get(CsvsortArguments.TypeArguments(values), timeProvider);
        AgateCsvTableOptions options = readerArguments.ToTableOptions() with
        {
            SkipLines = (BigInteger)values.GetAttribute("skip_lines")!,
            SniffLimit = CsvsortArguments.SniffLimit(values),
        };
        AgateWarnings warnings = new(streams.Error, readerArguments.Header == false);
        AgateTable table = AgateCsvTableReader.Read(AgateCsvInput.FromLines([.. inputFile.Lines], inputFile.IsStandardInput, inputFile.BufferBytes), options, tester, warnings);
        IReadOnlyList<int> key = ColumnIdentifiers.Parse(values.GetAttribute("columns") as string, new ColumnNames([.. table.ColumnNames], isTuple: true), values.GetColumnOffset());
        AgateTable sorted = AgateTableOrdering.OrderBy(table, key, CommonArguments.IsTrue(values.GetAttribute("ignore_case")), CommonArguments.IsTrue(values.GetAttribute("reverse")));
        sorted.WriteCsv(streams.Output, lineNumbers);
        return 0;
    }

    /// <summary>The tool's standard streams.</summary>
    private sealed record CsvsortStreams(TextReader Input, TextWriter Output, TextWriter Error);
}
