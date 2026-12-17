using System.Text;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Input;
using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Csvclean;

/// <summary>
/// csvkit 2.2.0's csvclean (<c>csvkit/utilities/csvclean.py</c>, run through <c>CSVKitUtility.run</c>): writes
/// the header and the checked rows to standard output, and when a check found errors, writes them as CSV to
/// standard error and exits 1.
/// </summary>
public static class CsvcleanTool
{
    /// <summary>The exit status when the checks found errors (<c>sys.exit(1)</c>, line 116).</summary>
    public const int ErrorsFoundExitCode = 1;

    /// <summary>Runs csvclean in the running process's surroundings.</summary>
    /// <param name="arguments">The arguments after the tool's name.</param>
    /// <param name="standardInput">Standard input.</param>
    /// <param name="standardOutput">Standard output.</param>
    /// <param name="standardError">Standard error.</param>
    /// <returns>The exit code: 0, 1 when errors were found or an exception ended the run, 2 for an argument error.</returns>
    public static int Run(IReadOnlyList<string> arguments, TextReader standardInput, TextWriter standardOutput, TextWriter standardError) =>
        Run(arguments, standardInput, standardOutput, standardError, CsvkitToolEnvironment.FromProcess());

    /// <summary>Runs csvclean.</summary>
    /// <param name="arguments">The arguments after the tool's name.</param>
    /// <param name="standardInput">Standard input.</param>
    /// <param name="standardOutput">Standard output.</param>
    /// <param name="standardError">Standard error.</param>
    /// <param name="environment">The tool's surroundings.</param>
    /// <returns>The exit code: 0, 1 when errors were found or an exception ended the run, 2 for an argument error.</returns>
    public static int Run(IReadOnlyList<string> arguments, TextReader standardInput, TextWriter standardOutput, TextWriter standardError, CsvkitToolEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(standardInput);
        ArgumentNullException.ThrowIfNull(standardOutput);
        ArgumentNullException.ThrowIfNull(standardError);
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentParser parser = CsvcleanArguments.CreateParser(environment.ReadEnvironmentVariable);
        ArgumentParseOutcome outcome = parser.Parse(arguments, environment.ParserConsole);
        if (outcome.Values is null)
        {
            return WriteOutcome(outcome, standardOutput, standardError);
        }

        CommonArguments values = new(outcome.Values);
        string encoding = (string)values.GetAttribute("encoding")!;
        try
        {
            return Clean(new CsvcleanRun(parser, values, standardInput, standardOutput, standardError, environment));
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

    private static int Clean(CsvcleanRun run)
    {
        CommonArguments values = run.Values;
        CsvReaderArguments readerArguments = values.ExtractCsvReaderArguments();
        bool lineNumbers = values.ExtractCsvWriterLineNumbers();
        CsvkitInputFile inputFile = CsvkitInputFile.Open(values.GetAttribute("input_path") as string, (string)values.GetAttribute("encoding")!, run.StandardInput, run.Environment.OpenFile);
        if (CommonArguments.IsTrue(values.GetAttributeOrNone("add_bom")))
        {
            run.StandardOutput.Write('\uFEFF');
        }

        if (values.AdditionalInputExpected(run.Environment.StandardInputIsTerminal))
        {
            run.StandardError.Write("No input file or piped data provided. Waiting for standard input:\n");
        }

        string? argumentError = CsvcleanArguments.FindArgumentError(values);
        if (argumentError is not null)
        {
            return WriteOutcome(run.Parser.Error(argumentError, run.Environment.ParserConsole), run.StandardOutput, run.StandardError);
        }

        RowChecker checker = new(readerArguments.CreateReader(values.SkipLines(inputFile.Lines)), CsvcleanArguments.CreateRowCheckerOptions(values));
        string? label = Label(values.GetAttribute("label") as string, inputFile);
        AgateCsvWriter outputWriter = new(run.StandardOutput, new CsvDialectOptions(), lineNumbers);
        outputWriter.WriteRow(checker.ColumnNames);
        foreach (IReadOnlyList<object?> row in checker.CheckedRows())
        {
            outputWriter.WriteRow(row);
        }

        if (checker.Errors.Count == 0)
        {
            return 0;
        }

        WriteErrors(checker, label, new AgateCsvWriter(run.StandardError, new CsvDialectOptions(), lineNumbers));
        return ErrorsFoundExitCode;
    }

    private static string? Label(string? label, CsvkitInputFile inputFile)
    {
        if (label != "-")
        {
            return label;
        }

        return inputFile.Path ?? "stdin";
    }

    private static void WriteErrors(RowChecker checker, string? label, AgateCsvWriter errorWriter)
    {
        bool labelled = !string.IsNullOrEmpty(label);
        List<object?> fieldNames = ["line_number", "msg", .. checker.ColumnNames];
        if (labelled)
        {
            fieldNames.Insert(0, "label");
        }

        errorWriter.WriteRow(fieldNames);
        foreach (CleanupError error in checker.Errors)
        {
            List<object?> row = [error.LineNumber, error.Message, .. error.Row];
            if (labelled)
            {
                row.Insert(0, label);
            }

            errorWriter.WriteRow(row);
        }
    }

    private sealed record CsvcleanRun(
        ArgumentParser Parser,
        CommonArguments Values,
        TextReader StandardInput,
        TextWriter StandardOutput,
        TextWriter StandardError,
        CsvkitToolEnvironment Environment);
}
