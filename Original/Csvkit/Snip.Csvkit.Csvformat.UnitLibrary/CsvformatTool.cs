using System.Text;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Input;
using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Csvformat;

/// <summary>
/// csvkit 2.2.0's csvformat (<c>csvkit/utilities/csvformat.py</c>, run through <c>CSVKitUtility.run</c>): reads the
/// input CSV and writes it again in the output dialect the <c>-D</c>, <c>-T</c>, <c>-A</c>, <c>-Q</c>, <c>-U</c>,
/// <c>-B</c>, <c>-P</c> and <c>-M</c> options describe.
/// </summary>
public static class CsvformatTool
{
    /// <summary>The exit status of <c>-U 2</c> until its agate table path is ported (BL-257).</summary>
    public const int NotYetPortedExitCode = 2;

    /// <summary>Runs csvformat in the running process's surroundings.</summary>
    /// <param name="arguments">The arguments after the tool's name.</param>
    /// <param name="standardInput">Standard input.</param>
    /// <param name="standardOutput">Standard output.</param>
    /// <param name="standardError">Standard error.</param>
    /// <returns>The exit code: 0, 1 when an exception ended the run, 2 for an argument error.</returns>
    public static int Run(IReadOnlyList<string> arguments, TextReader standardInput, TextWriter standardOutput, TextWriter standardError) =>
        Run(arguments, standardInput, standardOutput, standardError, CsvkitToolEnvironment.FromProcess());

    /// <summary>Runs csvformat.</summary>
    /// <param name="arguments">The arguments after the tool's name.</param>
    /// <param name="standardInput">Standard input.</param>
    /// <param name="standardOutput">Standard output.</param>
    /// <param name="standardError">Standard error.</param>
    /// <param name="environment">The tool's surroundings.</param>
    /// <returns>The exit code: 0, 1 when an exception ended the run, 2 for an argument error.</returns>
    public static int Run(IReadOnlyList<string> arguments, TextReader standardInput, TextWriter standardOutput, TextWriter standardError, CsvkitToolEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(standardInput);
        ArgumentNullException.ThrowIfNull(standardOutput);
        ArgumentNullException.ThrowIfNull(standardError);
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentParseOutcome outcome = CsvformatArguments.CreateParser(environment.ReadEnvironmentVariable).Parse(arguments, environment.ParserConsole);
        if (outcome.Values is null)
        {
            standardOutput.Write(outcome.StandardOutput);
            standardError.Write(outcome.StandardError);
            return outcome.ExitCode;
        }

        CommonArguments values = new(outcome.Values);
        try
        {
            return Format(values, new CsvformatStreams(standardInput, standardOutput, standardError), environment);
        }
        catch (Exception error) when (error is PythonException or DecoderFallbackException or AgateFieldSizeLimitException)
        {
            return CsvkitExceptionHandler.Report(error, CommonArguments.IsTrue(values.GetAttribute("verbose")), (string)values.GetAttribute("encoding")!, standardError);
        }
    }

    /// <summary><c>__init__</c>'s keyword arguments, then <c>run</c> and <c>main</c>.</summary>
    private static int Format(CommonArguments values, CsvformatStreams streams, CsvkitToolEnvironment environment)
    {
        CsvReaderArguments readerArguments = values.ExtractCsvReaderArguments();
        CsvDialectOptions writerOptions = CsvformatArguments.ExtractCsvWriterOptions(values);
        CsvkitInputFile inputFile = CsvkitInputFile.Open(values.GetAttribute("input_path") as string, (string)values.GetAttribute("encoding")!, streams.Input, environment.OpenFile);
        if (CommonArguments.IsTrue(values.GetAttributeOrNone("add_bom")))
        {
            streams.Output.Write('\uFEFF');
        }

        if (values.AdditionalInputExpected(environment.StandardInputIsTerminal))
        {
            streams.Error.Write("No input file or piped data provided. Waiting for standard input:\n");
        }

        AgateCsvWriter writer = new(streams.Output, writerOptions, values.ExtractCsvWriterLineNumbers());
        if (writerOptions.Quoting == CsvQuoting.NonNumeric)
        {
            streams.Error.Write("csvformat: -U 2 (--out-quoting 2) is not ported to snip yet\n");
            return NotYetPortedExitCode;
        }

        AgateCsvReader reader = readerArguments.CreateReader(values.SkipLines(inputFile.Lines));
        IEnumerator<IReadOnlyList<object?>> rows = ReadRows(reader, CommonArguments.IsTrue(values.GetAttribute("no_header_row"))).GetEnumerator();
        if (CommonArguments.IsTrue(values.GetAttribute("skip_header")))
        {
            Next(rows);
        }

        while (rows.MoveNext())
        {
            writer.WriteRow(rows.Current);
        }

        return 0;
    }

    /// <summary>
    /// The reader's rows; after <c>-H</c>, <c>make_default_headers</c> for the first row's width first, as
    /// <c>itertools.chain([headers, _row], reader)</c> gives them. An empty input under <c>-H</c> raises <c>StopIteration</c>.
    /// </summary>
    private static IEnumerable<IReadOnlyList<object?>> ReadRows(AgateCsvReader reader, bool noHeaderRow)
    {
        if (noHeaderRow)
        {
            IReadOnlyList<object?> first = reader.ReadRow() ?? throw StopIteration();
            yield return DefaultHeaders.Make(first.Count).Names;
            yield return first;
        }

        for (IReadOnlyList<object?>? row = reader.ReadRow(); row is not null; row = reader.ReadRow())
        {
            yield return row;
        }
    }

    /// <summary>Python's <c>next(reader)</c>: the row is dropped, and the end of the input raises <c>StopIteration</c>.</summary>
    private static void Next(IEnumerator<IReadOnlyList<object?>> rows)
    {
        if (!rows.MoveNext())
        {
            throw StopIteration();
        }
    }

    private static PythonException StopIteration() => new("StopIteration", string.Empty);

    private sealed record CsvformatStreams(TextReader Input, TextWriter Output, TextWriter Error);
}
