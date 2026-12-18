using System.Numerics;
using System.Text;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Input;
using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Csvjoin;

/// <summary>
/// csvkit 2.2.0's csvjoin (<c>csvkit/utilities/csvjoin.py</c>, run through <c>CSVKitUtility.run</c>): reads every
/// file into an agate table with inferred column types, joins them on <c>-c</c> columns (inner, or with
/// <c>--left</c>, <c>--right</c> or <c>--outer</c>) or, without <c>-c</c>, on row number, and writes the result.
/// </summary>
public static class CsvjoinTool
{
    /// <summary>Runs csvjoin in the running process's surroundings.</summary>
    /// <param name="arguments">The arguments after the tool's name.</param>
    /// <param name="standardInput">Standard input.</param>
    /// <param name="standardOutput">Standard output.</param>
    /// <param name="standardError">Standard error.</param>
    /// <returns>The exit code: 0, 1 when an exception ended the run, 2 for an argument error.</returns>
    public static int Run(IReadOnlyList<string> arguments, TextReader standardInput, TextWriter standardOutput, TextWriter standardError) =>
        Run(arguments, standardInput, standardOutput, standardError, CsvkitToolEnvironment.FromProcess());

    /// <summary>Runs csvjoin.</summary>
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
        ArgumentParser parser = CsvjoinArguments.CreateParser(environment.ReadEnvironmentVariable);
        ArgumentParseOutcome outcome = parser.Parse(arguments, environment.ParserConsole);
        if (outcome.Values is null)
        {
            return WriteOutcome(outcome, standardOutput, standardError);
        }

        CommonArguments values = new(outcome.Values);
        string encoding = (string)values.GetAttribute("encoding")!;
        try
        {
            return Join(parser, values, standardInput, standardOutput, standardError, environment);
        }
        catch (Exception error) when (error is PythonException or DecoderFallbackException or AgateFieldSizeLimitException or NotSupportedException)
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

    /// <summary><c>run</c> and <c>main</c> (cli.py lines 130-149, csvjoin.py lines 45-118).</summary>
    private static int Join(ArgumentParser parser, CommonArguments values, TextReader standardInput, TextWriter standardOutput, TextWriter standardError, CsvkitToolEnvironment environment)
    {
        CsvReaderArguments readerArguments = values.ExtractCsvReaderArguments();
        bool lineNumbers = values.ExtractCsvWriterLineNumbers();
        if (CommonArguments.IsTrue(values.GetAttribute("add_bom")))
        {
            standardOutput.Write('\uFEFF');
        }

        IReadOnlyList<string> paths = CsvjoinArguments.InputPaths(values);
        if (environment.StandardInputIsTerminal && paths.SequenceEqual(["-"]))
        {
            return WriteOutcome(parser.Error(CsvjoinArguments.NoInputError, environment.ParserConsole), standardOutput, standardError);
        }

        List<AgateCsvInput> inputs = OpenInputs(paths, (string)values.GetAttribute("encoding")!, standardInput, environment.OpenFile);
        string? argumentError = CsvjoinArguments.FindArgumentError(values);
        if (argumentError is not null)
        {
            return WriteOutcome(parser.Error(argumentError, environment.ParserConsole), standardOutput, standardError);
        }

        AgateWarnings warnings = new(standardError, readerArguments.Header == false);
        AgateCsvTableOptions options = readerArguments.ToTableOptions() with
        {
            SkipLines = (BigInteger)values.GetAttribute("skip_lines")!,
            SniffLimit = CsvjoinArguments.SniffLimit(values),
        };
        AgateTypeTester tester = CsvkitColumnTypes.Get(CsvjoinArguments.TypeArguments(values));
        List<AgateTable> tables = [.. inputs.Select(input => ReadAndClose(input, options, tester, warnings))];
        AgateTable joined = CsvjoinJoiner.Join(tables, CsvjoinArguments.Kind(values), CsvjoinArguments.JoinColumnNames(values), warnings);
        joined.WriteCsv(standardOutput, lineNumbers);
        return 0;
    }

    /// <summary>
    /// csvjoin.py lines 49-52: <c>_open_input_file</c> for each path. Standard input is one object for every
    /// <c>-</c> or empty path, and each open of it reconfigures its encoding, which fails for an unknown codec.
    /// </summary>
    private static List<AgateCsvInput> OpenInputs(IReadOnlyList<string> paths, string encoding, TextReader standardInput, Func<string, Stream> openFile)
    {
        AgateCsvInput sharedStandardInput = CsvjoinInput.StandardInput(standardInput);
        List<AgateCsvInput> inputs = [];
        foreach (string path in paths)
        {
            if (path is "" or "-")
            {
                PythonCodecs.Decode([], encoding);
                inputs.Add(sharedStandardInput);
            }
            else
            {
                inputs.Add(CsvjoinInput.File(path, encoding, openFile));
            }
        }

        return inputs;
    }

    /// <summary>csvjoin.py lines 74-82: <c>agate.Table.from_csv(f, ...)</c>, then <c>f.close()</c>.</summary>
    private static AgateTable ReadAndClose(AgateCsvInput input, AgateCsvTableOptions options, AgateTypeTester tester, AgateWarnings warnings)
    {
        AgateTable table = AgateCsvTableReader.Read(input, options, tester, warnings);
        input.Close();
        return table;
    }
}
