using System.Text;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Input;
using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Csvcut;

/// <summary>
/// csvkit 2.2.0's csvcut (<c>csvkit/utilities/csvcut.py</c> lines 39-57, run through <c>CSVKitUtility.run</c>):
/// lists the column names with <c>-n</c>, or writes the columns <c>-c</c> selects less those <c>-C</c> names,
/// a missing cell of a short row as empty, and with <c>-x</c> drops the rows whose cut cells are all false.
/// </summary>
public static class CsvcutTool
{
    /// <summary>Runs csvcut in the running process's surroundings.</summary>
    /// <param name="arguments">The arguments after the tool's name.</param>
    /// <param name="standardInput">Standard input.</param>
    /// <param name="standardOutput">Standard output.</param>
    /// <param name="standardError">Standard error.</param>
    /// <returns>The exit code: 0, 1 when an exception ended the run, 2 for an argument error.</returns>
    public static int Run(IReadOnlyList<string> arguments, TextReader standardInput, TextWriter standardOutput, TextWriter standardError) =>
        Run(arguments, standardInput, standardOutput, standardError, CsvkitToolEnvironment.FromProcess());

    /// <summary>Runs csvcut.</summary>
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
        ArgumentParseOutcome outcome = CsvcutArguments.CreateParser(environment.ReadEnvironmentVariable).Parse(arguments, environment.ParserConsole);
        if (outcome.Values is null)
        {
            standardOutput.Write(outcome.StandardOutput);
            standardError.Write(outcome.StandardError);
            return outcome.ExitCode;
        }

        CommonArguments values = new(outcome.Values);
        string encoding = (string)values.GetAttribute("encoding")!;
        try
        {
            Cut(values, encoding, standardInput, standardOutput, standardError, environment);
            return 0;
        }
        catch (Exception error) when (error is PythonException or DecoderFallbackException or AgateFieldSizeLimitException)
        {
            return CsvkitExceptionHandler.Report(error, CommonArguments.IsTrue(values.GetAttribute("verbose")), encoding, standardError);
        }
    }

    /// <summary>Python's truth value of a cut cell: <see langword="null"/>, an empty string and a zero float are false.</summary>
    /// <param name="cell">The cell.</param>
    /// <returns>Whether <c>any</c> counts it.</returns>
    internal static bool IsTrue(object? cell) => cell switch
    {
        double number => number != 0,
        _ => CommonArguments.IsTrue(cell),
    };

    private static void Cut(CommonArguments values, string encoding, TextReader standardInput, TextWriter standardOutput, TextWriter standardError, CsvkitToolEnvironment environment)
    {
        CsvReaderArguments readerArguments = values.ExtractCsvReaderArguments();
        bool lineNumbers = values.ExtractCsvWriterLineNumbers();
        CsvkitInputFile inputFile = CsvkitInputFile.Open(values.GetAttribute("input_path") as string, encoding, standardInput, environment.OpenFile);
        if (CommonArguments.IsTrue(values.GetAttributeOrNone("add_bom")))
        {
            standardOutput.Write('\uFEFF');
        }

        if (CommonArguments.IsTrue(values.GetAttribute("names_only")))
        {
            ColumnNameListing.Print(values, readerArguments, inputFile.Lines, standardOutput);
            return;
        }

        if (values.AdditionalInputExpected(environment.StandardInputIsTerminal))
        {
            standardError.Write("No input file or piped data provided. Waiting for standard input:\n");
        }

        ColumnSelection selection = ColumnSelection.Read(values, readerArguments, inputFile.Lines);
        AgateCsvWriter output = new(standardOutput, new CsvDialectOptions(), lineNumbers);
        WriteCut(selection, output, CommonArguments.IsTrue(values.GetAttribute("delete_empty")));
    }

    private static void WriteCut(ColumnSelection selection, AgateCsvWriter output, bool deleteEmpty)
    {
        output.WriteRow([.. selection.ColumnIds.Select(id => selection.ColumnNames.Names[id])]);
        foreach (IReadOnlyList<object?> row in selection.Rows)
        {
            object?[] cut = CutRow(row, selection.ColumnIds);
            if (!deleteEmpty || cut.Any(IsTrue))
            {
                output.WriteRow(cut);
            }
        }
    }

    /// <summary><c>[row[column_id] if column_id &lt; len(row) else None for column_id in column_ids]</c> (csvcut.py line 53).</summary>
    private static object?[] CutRow(IReadOnlyList<object?> row, IReadOnlyList<int> columnIds) =>
        [.. columnIds.Select(id => id < row.Count ? row[id] : null)];
}
