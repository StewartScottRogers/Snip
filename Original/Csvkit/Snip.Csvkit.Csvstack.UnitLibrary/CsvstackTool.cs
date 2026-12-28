using System.Text;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Input;
using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Csvstack;

/// <summary>
/// csvkit 2.2.0's csvstack (<c>csvkit/utilities/csvstack.py</c>, run through <c>CSVKitUtility.run</c>): writes
/// the union of the files' headers, then every file's rows under them, each with its <c>-g</c> group or, with
/// <c>--filenames</c>, its file name in a first column named by <c>-n</c> (default <c>group</c>). With <c>-H</c>
/// the first file's width gives the default headers and rows are stacked as they are.
/// </summary>
public static class CsvstackTool
{
    /// <summary>Runs csvstack in the running process's surroundings.</summary>
    /// <param name="arguments">The arguments after the tool's name.</param>
    /// <param name="standardInput">Standard input.</param>
    /// <param name="standardOutput">Standard output.</param>
    /// <param name="standardError">Standard error.</param>
    /// <returns>The exit code: 0, 1 when an exception ended the run, 2 for an argument error.</returns>
    public static int Run(IReadOnlyList<string> arguments, TextReader standardInput, TextWriter standardOutput, TextWriter standardError) =>
        Run(arguments, standardInput, standardOutput, standardError, CsvkitToolEnvironment.FromProcess());

    /// <summary>Runs csvstack.</summary>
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
        using PythonBufferedOutput buffered = new(standardOutput);
        return RunOver(arguments, standardInput, buffered, standardError, environment);
    }

    private static int RunOver(IReadOnlyList<string> arguments, TextReader standardInput, TextWriter standardOutput, TextWriter standardError, CsvkitToolEnvironment environment)
    {
        ArgumentParser parser = CsvstackArguments.CreateParser(environment.ReadEnvironmentVariable);
        ArgumentParseOutcome outcome = parser.Parse(arguments, environment.ParserConsole);
        if (outcome.Values is null)
        {
            return WriteOutcome(outcome, standardOutput, standardError);
        }

        CommonArguments values = new(outcome.Values);
        string encoding = (string)values.GetAttribute("encoding")!;
        try
        {
            return Stack(parser, values, standardInput, standardOutput, standardError, environment);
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

    /// <summary><c>run</c> and <c>main</c> up to the stacking (cli.py lines 130-149, csvstack.py lines 43-59).</summary>
    private static int Stack(ArgumentParser parser, CommonArguments values, TextReader standardInput, TextWriter standardOutput, TextWriter standardError, CsvkitToolEnvironment environment)
    {
        CsvReaderArguments readerArguments = values.ExtractCsvReaderArguments();
        bool lineNumbers = values.ExtractCsvWriterLineNumbers();
        WriteByteOrderMarkAndWaitingNotice(values, standardOutput, standardError, environment.StandardInputIsTerminal);
        string? argumentError = CsvstackArguments.FindArgumentError(values);
        if (argumentError is not null)
        {
            return WriteOutcome(parser.Error(argumentError, environment.ParserConsole), standardOutput, standardError);
        }

        CsvstackStacker stacker = new(values, readerArguments, CsvstackInput.StandardInput(standardInput, (string)values.GetAttribute("encoding")!), environment.OpenFile, OperatingSystem.IsWindows());
        stacker.Stack(standardOutput, lineNumbers);
        return 0;
    }
    /// <summary>
    /// <c>run</c>'s <c>--add-bom</c> (cli.py lines 138-139), then <c>main</c>'s notice when standard input is a
    /// terminal and the only input (csvstack.py lines 44-45).
    /// </summary>
    private static void WriteByteOrderMarkAndWaitingNotice(CommonArguments values, TextWriter standardOutput, TextWriter standardError, bool standardInputIsTerminal)
    {
        if (CommonArguments.IsTrue(values.GetAttribute("add_bom")))
        {
            standardOutput.Write('\uFEFF');
        }

        if (standardInputIsTerminal && CsvstackArguments.InputPaths(values).SequenceEqual(["-"]))
        {
            standardError.Write("No input file or piped data provided. Waiting for standard input:\n");
        }
    }
}
