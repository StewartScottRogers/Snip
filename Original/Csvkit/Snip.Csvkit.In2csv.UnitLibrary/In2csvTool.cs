using System.Text;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Input;
using Snip.Csvkit.Arguments.Parsing;
using Snip.SideEffects;

namespace Snip.Csvkit.In2csv;

/// <summary>
/// csvkit 2.2.0's in2csv (<c>csvkit/utilities/in2csv.py</c>, run through <c>CSVKitUtility.run</c>): <c>csv</c>
/// through agate's <c>Table.from_csv</c>, <c>fixed</c> through <c>fixed2csv</c> and a schema, <c>json</c> and
/// <c>ndjson</c> through <c>Table.from_json</c>, <c>geojson</c> through <c>geojson2csv</c>, <c>xlsx</c> through
/// agate-excel's <c>from_xlsx</c> over openpyxl, <c>xls</c> through its <c>from_xls</c> over xlrd, and <c>dbf</c>
/// through agate-dbf's <c>from_dbf</c> over dbfread. An <c>xls</c> file from before Excel 5.0 ends in
/// <c>NotImplementedError</c> until its layout is ported (ADR-0223).
/// </summary>
public static class In2csvTool
{
    /// <summary>Runs in2csv in the running process's surroundings.</summary>
    /// <param name="arguments">The arguments after the tool's name.</param>
    /// <param name="standardInput">Standard input.</param>
    /// <param name="standardOutput">Standard output.</param>
    /// <param name="standardError">Standard error.</param>
    /// <returns>The exit code: 0, 1 when an exception ended the run, 2 for an argument error.</returns>
    public static int Run(IReadOnlyList<string> arguments, TextReader standardInput, TextWriter standardOutput, TextWriter standardError) =>
        Run(arguments, standardInput, standardOutput, standardError, CsvkitToolEnvironment.FromProcess());

    /// <summary>Runs in2csv.</summary>
    /// <param name="arguments">The arguments after the tool's name.</param>
    /// <param name="standardInput">Standard input.</param>
    /// <param name="standardOutput">Standard output.</param>
    /// <param name="standardError">Standard error.</param>
    /// <param name="environment">The tool's surroundings.</param>
    /// <param name="timeProvider">The clock type inference reads for relative dates; the system clock when omitted.</param>
    /// <param name="createFile">Creates (or truncates) a file <c>--write-sheets</c> writes; on the disk when omitted, unless file writes are refused (ADR-0213).</param>
    /// <returns>The exit code: 0, 1 when an exception ended the run, 2 for an argument error.</returns>
    public static int Run(IReadOnlyList<string> arguments, TextReader standardInput, TextWriter standardOutput, TextWriter standardError, CsvkitToolEnvironment environment, TimeProvider? timeProvider = null, Func<string, Stream>? createFile = null)
    {
        ArgumentNullException.ThrowIfNull(standardInput);
        ArgumentNullException.ThrowIfNull(standardOutput);
        ArgumentNullException.ThrowIfNull(standardError);
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentParser parser = In2csvArguments.CreateParser(environment.ReadEnvironmentVariable);
        ArgumentParseOutcome outcome = parser.Parse(arguments, environment.ParserConsole);
        if (outcome.Values is null)
        {
            return WriteOutcome(outcome, standardOutput, standardError);
        }

        CommonArguments values = new(outcome.Values);
        string encoding = (string)values.GetAttribute("encoding")!;
        In2csvStreams streams = new(standardInput, standardOutput, standardError, environment, timeProvider, createFile ?? CreateFile);
        try
        {
            return Convert(parser, values, streams);
        }
        catch (Exception error) when (error is PythonException or DecoderFallbackException or AgateFieldSizeLimitException)
        {
            return CsvkitExceptionHandler.Report(error, CommonArguments.IsTrue(values.GetAttribute("verbose")), encoding, standardError);
        }
    }

    /// <summary>Creates a sheet's file as Python does: another process may have it open, unless that one refuses writers (ADR-0305).</summary>
    private static FileStream CreateFile(string path)
    {
        SideEffectGate.ThrowIfFileWriteRefused(path);
        string target = SystemPathFollowing.OnDisk.WithoutParentReferences(path, Environment.CurrentDirectory, OperatingSystem.IsWindows());
        return new FileStream(target, FileMode.Create, FileAccess.Write, FileShare.ReadWrite);
    }

    private static int WriteOutcome(ArgumentParseOutcome outcome, TextWriter standardOutput, TextWriter standardError)
    {
        standardOutput.Write(outcome.StandardOutput);
        standardError.Write(outcome.StandardError);
        return outcome.ExitCode;
    }

    /// <summary><c>run</c>'s <c>--add-bom</c> (cli.py lines 138-139), then <c>main</c> (in2csv.py lines 87-211).</summary>
    private static int Convert(ArgumentParser parser, CommonArguments values, In2csvStreams streams)
    {
        CsvReaderArguments readerArguments = values.ExtractCsvReaderArguments();
        bool lineNumbers = values.ExtractCsvWriterLineNumbers();
        if (CommonArguments.IsTrue(values.GetAttribute("add_bom")))
        {
            streams.Output.Write('\uFEFF');
        }

        (string? format, string? error) = In2csvArguments.ChooseFormat(values);
        if (format is null)
        {
            return WriteOutcome(parser.Error(error!, streams.Environment.ParserConsole), streams.Output, streams.Error);
        }

        In2csvBinaryConversion binary = new(values, streams);
        if (CommonArguments.IsTrue(values.GetAttribute("names_only")))
        {
            binary.WriteSheetNames(format);
            return 0;
        }

        ConvertFormat(format, values, readerArguments, lineNumbers, streams, binary);
        if (IsExcel(format))
        {
            binary.WriteSheets(format, lineNumbers);
        }
        else
        {
            WriteSheetsAfterConversion(values);
        }

        return 0;
    }

    private static bool IsExcel(string format) => format is "xls" or "xlsx";

    /// <summary>
    /// Lines 114-175 for one format: the input and schema opened lazily, a fixed-width input refused without a
    /// schema, the column types, then the conversion; <c>xls</c>, <c>xlsx</c> and <c>dbf</c> go to their readers.
    /// </summary>
    private static void ConvertFormat(string format, CommonArguments values, CsvReaderArguments readerArguments, bool lineNumbers, In2csvStreams streams, In2csvBinaryConversion binary)
    {
        if (format == "xls")
        {
            binary.WriteXls(lineNumbers);
            return;
        }

        if (format == "xlsx")
        {
            binary.WriteXlsx(lineNumbers);
            return;
        }

        if (format == "dbf")
        {
            binary.WriteDbf(lineNumbers);
            return;
        }

        CsvkitInputFile input = OpenInput(values, values.GetAttribute("input_path") as string, streams);
        CsvkitInputFile? schema = OpenSchema(format, values, streams);

        IReadOnlyList<AgateDataType> possibleTypes = CsvkitColumnTypes.Get(TypeArguments(values), streams.TimeProvider).PossibleTypes;
        new In2csvConversion(values, readerArguments, input, streams, possibleTypes, lineNumbers).Write(format, schema);
    }

    /// <summary>Lines 124-127: the <c>-s</c> file, or none; a fixed-width input without one is refused.</summary>
    private static CsvkitInputFile? OpenSchema(string format, CommonArguments values, In2csvStreams streams)
    {
        string? schemaPath = values.GetAttribute("schema") as string;
        if (!string.IsNullOrEmpty(schemaPath))
        {
            return OpenInput(values, schemaPath, streams);
        }

        return format == "fixed" ? throw new PythonException("ValueError", "schema must not be null when format is \"fixed\"") : null;
    }

    /// <summary><c>_open_input_file(path)</c> (cli.py lines 268-294): standard input or the file, decoded with <c>-e</c>.</summary>
    private static CsvkitInputFile OpenInput(CommonArguments values, string? path, In2csvStreams streams) =>
        CsvkitInputFile.Open(path, (string)values.GetAttribute("encoding")!, streams.Input, streams.Environment.OpenFile);

    /// <summary>
    /// in2csv.py lines 177-200 for a text format: <c>--write-sheets -</c> asks openpyxl for the sheet names of a
    /// file that is not a workbook, and any other value reaches <c>tables</c> before a branch assigns it.
    /// </summary>
    private static void WriteSheetsAfterConversion(CommonArguments values)
    {
        if (values.GetAttribute("write_sheets") is not string writeSheets || writeSheets.Length == 0)
        {
            return;
        }

        throw writeSheets == "-"
            ? new PythonException("zipfile.BadZipFile", "File is not a zip file")
            : new PythonException("UnboundLocalError", "cannot access local variable 'tables' where it is not associated with a value");
    }

    /// <summary>What <c>get_column_types</c> reads from <c>self.args</c> (cli.py lines 352-389).</summary>
    internal static CsvkitTypeArguments TypeArguments(CommonArguments values) => new(
        Blanks: CommonArguments.IsTrue(values.GetAttribute("blanks")),
        NullValues: [.. ((IEnumerable<object?>)values.GetAttribute("null_values")!).Cast<string>()],
        NoInference: CommonArguments.IsTrue(values.GetAttribute("no_inference")),
        Locale: (string)values.GetAttribute("locale")!,
        NoLeadingZeroes: CommonArguments.IsTrue(values.GetAttribute("no_leading_zeroes")),
        DateFormat: values.GetAttribute("date_format") as string,
        DatetimeFormat: values.GetAttribute("datetime_format") as string);

    /// <summary>The sniff limit <c>main</c> passes on: -1 means the whole file (line 122).</summary>
    internal static System.Numerics.BigInteger SniffLimit(CommonArguments values) => (System.Numerics.BigInteger)values.GetAttribute("sniff_limit")!;
}
