using System.Text;
using System.Text.RegularExpressions;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Input;
using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Csvgrep;

/// <summary>
/// csvkit 2.2.0's csvgrep (<c>csvkit/utilities/csvgrep.py</c>, run through <c>CSVKitUtility.run</c>): writes the
/// header and the rows whose searched columns match <c>-m</c>, <c>-r</c> or a line of <c>-f</c>.
/// </summary>
public static class CsvgrepTool
{
    /// <summary>Runs csvgrep in the running process's surroundings.</summary>
    /// <param name="arguments">The arguments after the tool's name.</param>
    /// <param name="standardInput">Standard input.</param>
    /// <param name="standardOutput">Standard output.</param>
    /// <param name="standardError">Standard error.</param>
    /// <returns>The exit code: 0, 1 when an exception ended the run, 2 for an argument error.</returns>
    public static int Run(IReadOnlyList<string> arguments, TextReader standardInput, TextWriter standardOutput, TextWriter standardError) =>
        Run(arguments, standardInput, standardOutput, standardError, CsvkitToolEnvironment.FromProcess());

    /// <summary>Runs csvgrep.</summary>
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
        ArgumentParser parser = CsvgrepArguments.CreateParser(environment.ReadEnvironmentVariable);
        ArgumentParseOutcome outcome = parser.Parse(arguments, environment.ParserConsole);
        if (outcome.Values is null)
        {
            return WriteOutcome(outcome, standardOutput, standardError);
        }

        CommonArguments values = new(outcome.Values);
        MatchFile? matchFile;
        try
        {
            matchFile = values.GetAttribute("matchfile") is string path ? MatchFile.Open(path, standardInput, environment.OpenFile) : null;
        }
        catch (MatchFileOpenException error)
        {
            return WriteOutcome(parser.Error($"argument -f/--file: {error.Message}", environment.ParserConsole), standardOutput, standardError);
        }

        CsvgrepRun run = new(parser, values, matchFile, standardInput, standardOutput, standardError, environment);
        try
        {
            return Grep(run);
        }
        catch (Exception error) when (error is PythonException or DecoderFallbackException or AgateFieldSizeLimitException)
        {
            return CsvkitExceptionHandler.Report(error, CommonArguments.IsTrue(values.GetAttribute("verbose")), (string)values.GetAttribute("encoding")!, standardError);
        }
    }

    private static int WriteOutcome(ArgumentParseOutcome outcome, TextWriter standardOutput, TextWriter standardError)
    {
        standardOutput.Write(outcome.StandardOutput);
        standardError.Write(outcome.StandardError);
        return outcome.ExitCode;
    }

    /// <summary><c>run</c> and <c>main</c> (csvgrep.py lines 42-81).</summary>
    private static int Grep(CsvgrepRun run)
    {
        CommonArguments values = run.Values;
        CsvReaderArguments readerArguments = values.ExtractCsvReaderArguments();
        bool lineNumbers = values.ExtractCsvWriterLineNumbers();
        CsvkitInputFile inputFile = CsvkitInputFile.Open(values.GetAttribute("input_path") as string, (string)values.GetAttribute("encoding")!, run.StandardInput, run.Environment.OpenFile);
        if (CommonArguments.IsTrue(values.GetAttributeOrNone("add_bom")))
        {
            run.StandardOutput.Write('\uFEFF');
        }

        if (CommonArguments.IsTrue(values.GetAttribute("names_only")))
        {
            ColumnNameListing.Print(values, readerArguments, inputFile.Lines, run.StandardOutput);
            return 0;
        }

        if (values.AdditionalInputExpected(run.Environment.StandardInputIsTerminal))
        {
            run.StandardError.Write("No input file or piped data provided. Waiting for standard input:\n");
        }

        string? argumentError = CsvgrepArguments.FindArgumentError(values);
        if (argumentError is not null)
        {
            return WriteOutcome(run.Parser.Error(argumentError, run.Environment.ParserConsole), run.StandardOutput, run.StandardError);
        }

        ColumnSelection selection = ColumnSelection.Read(values, readerArguments, inputFile.Lines, lineNumbers);
        RowFilter filter = new(selection.ColumnIds, CreateTest(values, run.MatchFile), CommonArguments.IsTrue(values.GetAttribute("any_match")), CommonArguments.IsTrue(values.GetAttribute("inverse")));
        AgateCsvWriter writer = new(run.StandardOutput, new CsvDialectOptions());
        writer.WriteRow(selection.ColumnNames.Names);
        foreach (IReadOnlyList<object?> row in filter.Filter(selection.Rows))
        {
            writer.WriteRow(row);
        }

        return 0;
    }

    /// <summary>
    /// The pattern of lines 61-71: a true <c>-r</c> compiled, else the <c>-f</c> lines, else <c>-m</c> as a
    /// substring; <see langword="null"/> when that is an empty or absent <c>-m</c>, which tests nothing.
    /// </summary>
    private static Func<string, bool>? CreateTest(CommonArguments values, MatchFile? matchFile)
    {
        if (values.GetAttribute("regex") is string { Length: > 0 } regex)
        {
            Regex compiled = PythonRegex.Compile(regex);
            return compiled.IsMatch;
        }

        if (matchFile is not null)
        {
            IReadOnlySet<string> lines = matchFile.ReadStrippedLines();
            return lines.Contains;
        }

        return values.GetAttribute("pattern") is string { Length: > 0 } pattern
            ? value => value.Contains(pattern, StringComparison.Ordinal)
            : null;
    }

    private sealed record CsvgrepRun(
        ArgumentParser Parser,
        CommonArguments Values,
        MatchFile? MatchFile,
        TextReader StandardInput,
        TextWriter StandardOutput,
        TextWriter StandardError,
        CsvkitToolEnvironment Environment);
}
