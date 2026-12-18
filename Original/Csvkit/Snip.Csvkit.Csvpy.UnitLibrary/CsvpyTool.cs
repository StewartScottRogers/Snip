using System.Numerics;
using System.Text;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Input;
using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Csvpy;

/// <summary>
/// csvkit 2.2.0's csvpy (<c>csvkit/utilities/csvpy.py</c>, run through <c>CSVKitUtility.run</c>) up to the Python
/// shell: refuses standard input, opens the file and loads it as an <c>agate.csv.reader</c>, a
/// <c>DictReader</c> (<c>--dict</c>) or an <c>agate.Table</c> (<c>--agate</c>), failing as csvkit fails. Where
/// csvkit would start the shell, it writes <see cref="NoShellMessage"/> to standard error and exits 1 (ADR-0153).
/// </summary>
public static class CsvpyTool
{
    /// <summary>What csvpy writes to standard error after a successful load, in place of the shell (ADR-0153).</summary>
    public const string NoShellMessage = "csvpy: Snip does not embed a Python interpreter, so there is no shell to start.\n";

    /// <summary>The exit code after a successful load: a tool failure, not argparse's 2 (ADR-0153).</summary>
    public const int NoShellExitCode = 1;

    /// <summary>Runs csvpy in the running process's surroundings.</summary>
    /// <param name="arguments">The arguments after the tool's name.</param>
    /// <param name="standardInput">Standard input.</param>
    /// <param name="standardOutput">Standard output.</param>
    /// <param name="standardError">Standard error.</param>
    /// <returns>The exit code: 0 for <c>-h</c> and <c>-V</c>, 1 when an exception ended the run or the file loaded, 2 for an argument error.</returns>
    public static int Run(IReadOnlyList<string> arguments, TextReader standardInput, TextWriter standardOutput, TextWriter standardError) =>
        Run(arguments, standardInput, standardOutput, standardError, CsvkitToolEnvironment.FromProcess());

    /// <summary>Runs csvpy.</summary>
    /// <param name="arguments">The arguments after the tool's name.</param>
    /// <param name="standardInput">Standard input.</param>
    /// <param name="standardOutput">Standard output.</param>
    /// <param name="standardError">Standard error.</param>
    /// <param name="environment">The tool's surroundings.</param>
    /// <returns>The exit code: 0 for <c>-h</c> and <c>-V</c>, 1 when an exception ended the run or the file loaded, 2 for an argument error.</returns>
    public static int Run(IReadOnlyList<string> arguments, TextReader standardInput, TextWriter standardOutput, TextWriter standardError, CsvkitToolEnvironment environment) =>
        Run(arguments, standardInput, standardOutput, standardError, environment, TimeProvider.System);

    /// <summary>Runs csvpy with the clock <c>--agate</c>'s type inference reads today's date from.</summary>
    internal static int Run(IReadOnlyList<string> arguments, TextReader standardInput, TextWriter standardOutput, TextWriter standardError, CsvkitToolEnvironment environment, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(standardInput);
        ArgumentNullException.ThrowIfNull(standardOutput);
        ArgumentNullException.ThrowIfNull(standardError);
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentParser parser = CsvpyArguments.CreateParser(environment.ReadEnvironmentVariable);
        ArgumentParseOutcome outcome = parser.Parse(arguments, environment.ParserConsole);
        if (outcome.Values is null)
        {
            return WriteOutcome(outcome, standardOutput, standardError);
        }

        CommonArguments values = new(outcome.Values);
        string encoding = (string)values.GetAttribute("encoding")!;
        try
        {
            return Load(parser, values, new CsvpyStreams(standardInput, standardOutput, standardError), environment, timeProvider);
        }
        catch (Exception error) when (error is PythonException or DecoderFallbackException or AgateFieldSizeLimitException or NotSupportedException)
        {
            return CsvkitExceptionHandler.Report(AsPythonException(error), CommonArguments.IsTrue(values.GetAttribute("verbose")), encoding, standardError);
        }
    }

    /// <summary>
    /// The exception as Python names it: agate's <c>FieldSizeLimitError</c> (<c>agate/exceptions.py</c>) for
    /// <see cref="AgateFieldSizeLimitException"/>, whose .NET name the handler would otherwise print.
    /// </summary>
    internal static Exception AsPythonException(Exception error) =>
        error is AgateFieldSizeLimitException ? new PythonException("agate.exceptions.FieldSizeLimitError", error.Message) : error;

    private static int WriteOutcome(ArgumentParseOutcome outcome, TextWriter standardOutput, TextWriter standardError)
    {
        standardOutput.Write(outcome.StandardOutput);
        standardError.Write(outcome.StandardError);
        return outcome.ExitCode;
    }

    /// <summary><c>run</c> (cli.py lines 130-149) and <c>main</c> (csvpy.py lines 34-69), stopping where the shell would start.</summary>
    private static int Load(ArgumentParser parser, CommonArguments values, CsvpyStreams streams, CsvkitToolEnvironment environment, TimeProvider timeProvider)
    {
        CsvReaderArguments readerArguments = values.ExtractCsvReaderArguments();
        string encoding = (string)values.GetAttribute("encoding")!;
        CsvkitInputFile inputFile = CsvkitInputFile.Open(values.GetAttribute("input_path") as string, encoding, streams.Input, environment.OpenFile);
        if (inputFile.IsStandardInput)
        {
            CsvpyFileOpening.LookUpCodec(encoding);
            return WriteOutcome(parser.Error(CsvpyArguments.StandardInputError, environment.ParserConsole), streams.Output, streams.Error);
        }

        CsvpyFileOpening.Open(inputFile.Path!, encoding, environment.OpenFile);
        if (CommonArguments.IsTrue(values.GetAttribute("as_dict")))
        {
            _ = LoadDictReader(values, readerArguments, inputFile);
        }
        else if (CommonArguments.IsTrue(values.GetAttribute("as_agate")))
        {
            _ = LoadTable(values, readerArguments, inputFile, streams.Error, timeProvider);
        }
        else
        {
            _ = readerArguments.CreateReader(SkipLines(values, inputFile));
        }

        streams.Error.Write(NoShellMessage);
        return NoShellExitCode;
    }

    /// <summary>
    /// <c>skip_lines</c> (cli.py lines 396-404), which reads the <c>-K</c> lines at once: the file is read when
    /// any line is skipped, and the lines after them are what the reader is given.
    /// </summary>
    private static IEnumerable<string> SkipLines(CommonArguments values, CsvkitInputFile inputFile)
    {
        if ((BigInteger)values.GetAttribute("skip_lines")! > BigInteger.Zero)
        {
            return [.. values.SkipLines(inputFile.Lines)];
        }

        return values.SkipLines(inputFile.Lines);
    }

    /// <summary>
    /// <c>agate.csv.DictReader(input_file, **reader_kwargs)</c> (csvpy.py lines 44-49 and 69), CPython's
    /// <c>csv.DictReader</c>: its <c>csv.reader(f, 'excel', **kwds)</c> refuses the <c>header</c> keyword
    /// <c>-H</c> adds (<c>Python/getargs.c</c> <c>error_unexpected_keyword_arg</c>), then validates the dialect.
    /// </summary>
    private static CsvDictReader LoadDictReader(CommonArguments values, CsvReaderArguments readerArguments, CsvkitInputFile inputFile)
    {
        IEnumerable<string> lines = SkipLines(values, inputFile);
        if (readerArguments.Header == false)
        {
            throw new PythonException("TypeError", "this function got an unexpected keyword argument 'header'");
        }

        return new CsvDictReader(new CsvReader(lines, CsvDialect.Create(readerArguments.Options)));
    }

    /// <summary>
    /// <c>agate.Table.from_csv(input_file, skip_lines=..., sniff_limit=..., column_types=..., **reader_kwargs)</c>
    /// (csvpy.py lines 50-61 and 69), read as csvsort reads its table (ADR-0151).
    /// </summary>
    private static AgateTable LoadTable(CommonArguments values, CsvReaderArguments readerArguments, CsvkitInputFile inputFile, TextWriter standardError, TimeProvider timeProvider)
    {
        AgateTypeTester tester = CsvkitColumnTypes.Get(CsvpyArguments.TypeArguments(values), timeProvider);
        AgateCsvTableOptions options = readerArguments.ToTableOptions() with
        {
            SkipLines = (BigInteger)values.GetAttribute("skip_lines")!,
            SniffLimit = CsvpyArguments.SniffLimit(values),
        };
        AgateWarnings warnings = new(standardError, readerArguments.Header == false);
        return AgateCsvTableReader.Read(AgateCsvInput.FromLines([.. inputFile.Lines], isStandardInput: false), options, tester, warnings);
    }

    /// <summary>The tool's standard streams.</summary>
    private sealed record CsvpyStreams(TextReader Input, TextWriter Output, TextWriter Error);
}
